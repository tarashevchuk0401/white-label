# Design

## Context

Today the Identity module is built directly on ASP.NET Core Identity's generic EF store:
`AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`, wired up in
`Program.cs` via `AddIdentityCore().AddRoles<ApplicationRole>().AddSignInManager()
.AddEntityFrameworkStores<AppDbContext>()`. That generates seven tables (`AspNetUsers`,
`AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`,
`AspNetUserTokens`) and a dozen+ columns on `AspNetUsers` alone, most of which this app never
reads or writes (confirmed by grep: no code outside the generated migrations touches
`UserClaim`/`UserLogin`/`UserToken`, email confirmation, phone, or 2FA). `AuthService` only ever
calls `UserManager.CreateAsync`, `AddToRoleAsync` (once, at registration), `GetRolesAsync`,
`FindByEmailAsync`/`FindByIdAsync`, and `SignInManager.CheckPasswordSignInAsync`. See
`proposal.md` for the full list of what's removed and why.

The module's own files (`ApplicationUser.cs`, `RefreshToken.cs`, `IRefreshTokenStore.cs`, etc.)
currently sit flat in `Modules/Identity/`, while `Controllers/` and `Services/` are already
proper subfolders — this change follows the user's chosen scope (see below) and tidies that
without a full project-per-layer restructuring.

**Assumption**: this app has no production users yet, or losing/recreating existing dev/test
data is acceptable. The new schema is not upgrade-compatible with the old one (see Migration
Plan and Open Questions).

## Goals / Non-Goals

**Goals:**
- Cut `AspNetUsers` down to only the columns this app actually reads or writes; drop the six
  unused ancillary tables; rename `AspNetUsers` → `Users`.
- Store role as a single enum column instead of a join-table-backed multi-role model.
- Make email (login/registration) and tenant-slug (resolution) matching case-insensitive.
- Explain the resulting structure in terms a frontend/NestJS developer already knows, and tidy
  the Identity module's folder layout to match its own `Controllers/`/`Services/` convention.

**Non-Goals (per the user's own scope choices during proposal):**
- No database-level case-insensitive collation (`citext`) — normalization happens in app code
  at the write/lookup boundary instead (see Decisions).
- No restructuring into separate Domain/Application/Infrastructure/Presentation projects — the
  existing modular-monolith/layered-per-module structure (documented in `CLAUDE.md`) stays;
  this change only adds a doc explaining it and tidies folders *within* the Identity module.
- No change to `/api/auth/*` request/response shapes, JWT claim names, cookie behavior, or
  refresh-token rotation/reuse-detection logic — those are already correct and untouched.
- No change to the password hashing algorithm.

## Decisions

### Replace the Identity EF store with the module's own repository, keep `PasswordHasher`
`AppDbContext` stops inheriting `IdentityDbContext<...>` and becomes a plain `DbContext` (like
every other module will be). `ApplicationUser` becomes a plain entity (implements
`ITenantScoped`, like today, but no longer extends `IdentityUser<Guid>`). The Identity module
defines `IUserRepository` (mirroring the existing `ITenantRepository`/`IRefreshTokenStore`
pattern); Host implements it as `EfUserRepository`, registered the same way
`EfTenantRepository`/`EfRefreshTokenStore` are today.

Password hashing/verification is **not** reimplemented — `AuthService` calls
`Microsoft.AspNetCore.Identity.PasswordHasher<ApplicationUser>` directly. That's the same
hashing code `UserManager` was calling internally; only the surrounding orchestration
(`UserManager`/`SignInManager`'s generic, multi-provider machinery) is dropped.

*NestJS analogy*: this is like replacing a generic `@nestjs/passport` + TypeORM `User` entity
that supports local/OAuth/2FA/claims out of the box with your own `UsersModule`: a `User` entity,
a `UsersRepository`, and calling `bcrypt` (or here, `PasswordHasher`) directly in your auth
service — you keep the hashing library, drop the generic framework scaffolding you don't use.

**Alternative considered**: keep `UserManager`/`SignInManager` but implement a slimmer custom
`IUserStore<ApplicationUser>` (only `IUserPasswordStore`/`IUserLockoutStore`, skipping
`IUserRoleStore`/`IUserClaimStore`/etc.) to still drop the six unused tables. Rejected: still
carries `UserManager`'s generic validation/options surface and the `NormalizedUserName` concept
baked into `IUserStore`'s contract, which is exactly what's being removed — a bespoke repository
is simpler to read top-to-bottom and matches the pattern every other module already uses for its
own data access.

### Role as a native Postgres enum column
`Role` becomes a C# `enum { Member, Admin }`, mapped to a native Postgres enum type (via Npgsql's
`MapEnum<Role>()`/`modelBuilder.HasPostgresEnum<Role>()`) rather than a plain `int` or `varchar`.
Chosen because it's the most literal reading of "stored in the DB as an enum" — `SELECT * FROM
"Users"` shows `Admin`/`Member` directly, not an opaque `0`/`1`, with the database itself
rejecting any other value.

**Non-obvious wrinkle to flag in the architecture doc**: `[Authorize(Roles = AppRoles.Admin)]`
requires a compile-time constant string — C# attributes can't take an enum member directly. A
small `internal static class RoleNames` (or similar) keeps `nameof(Role.Admin)`-equivalent
constants around purely for attribute usage; the entity, JWT claim population, and every other
read/write use the `Role` enum itself. This is why a "stringly-typed" piece survives even though
the DB column is a real enum — not an oversight.

**Alternative considered**: `HasConversion<string>()` to a plain `varchar` column. Simpler
migration, portable to non-Postgres databases. Rejected because it doesn't actually change what's
*stored* — the column remains a free-text `varchar` that happens to hold enum-like strings, not a
type the database enforces, which is a weaker fit for "I want it stored as an enum."

### Case-insensitivity: normalize at the write/lookup boundary (no DB collation extension)
Per the user's explicit choice, there's no `citext` and no Postgres collation change. Instead:
- `Email` (on `Users`) and `Slug` (on `Tenant`) are lowercased once, at the point of write
  (registration; tenant creation).
- Every lookup (`FindByEmailAsync`, `FindBySlugAsync`, and `TenantResolutionMiddleware`'s
  subdomain-label extraction) lowercases its input before comparing.
- A single small normalization helper is shared by both call sites so the rule lives in one
  place, not copy-pasted.

**Trade-off accepted**: unlike a DB-level collation, this requires every read/write path to go
through the repository methods that apply it — a raw `Set<ApplicationUser>().Where(u => u.Email
== rawInput)` written elsewhere would silently reintroduce case-sensitivity. Mitigated by (a)
funneling all Identity/tenant data access through `IUserRepository`/`ITenantRepository` (already
the pattern — no module queries `AppDbContext` directly today) and (b) the case-insensitive
scenarios now captured in `specs/user-authentication` and `specs/tenant-resolution`, so tests
guard the behavior going forward.

### Drop `UserName`, keep only `Email` as the login identifier
`AuthService.RegisterAsync` has always set `UserName = email`; there is no username concept
distinct from email anywhere in this app. Keeping both was pure duplication, so `UserName` is
dropped and `Email` is the sole identifier column.

### Lockout: keep only the two columns that drive it
`CheckPasswordSignInAsync(..., lockoutOnFailure: true)` uses Identity's default lockout policy
(5 failed attempts, 5-minute lockout) via `AccessFailedCount` and `LockoutEnd`. Those two columns
are kept and the same policy is reimplemented explicitly (as named constants, not an implicit
framework default) in the new repository/service. `LockoutEnabled` is dropped — the app never
toggles it per-user, so a per-row flag is a column for a value that's always `true`.

### Folder tidy-up, not a project split
Inside `Modules/Identity/`, entity classes move to `Entities/` and repository interfaces to
`Repositories/`, alongside the existing `Controllers/`/`Services/`. `SharedKernel` is left as-is
(it isn't a "module" the layering convention targets). The new `backend/ARCHITECTURE.md`
explains this mapping in Clean Architecture and NestJS terms — see tasks.md.

## Risks / Trade-offs

- **[Destructive schema change]** The new `Users` table/columns are not compatible with the
  current `AspNetUsers` shape → local/CI Postgres volumes and Testcontainers databases are
  recreated from the new migration, not upgraded in place. See Migration Plan and Open
  Questions for the production-data question.
- **[Losing `IPasswordValidator`/`IUserValidator` pluggability]** Today only
  `Password.RequiredLength = 8` is configured. The custom repository/service reimplements that
  one check explicitly. If more password/user validation rules are added later, they'll need to
  be written by hand instead of configured via Identity options — acceptable trade-off for the
  simplicity gained now; worth revisiting only if validation needs grow substantially.
- **[Case-insensitivity relies on discipline, not the database]** See the trade-off noted under
  that decision above; mitigated by centralizing all access through the repositories and the new
  spec scenarios.
- **[Postgres native enum columns are less flexible to evolve]** Adding a new `Role` value later
  is a simple `ALTER TYPE ... ADD VALUE` migration; renaming or removing one is harder than with
  a plain string/int column. Acceptable since role names change rarely and the readability payoff
  is the point of this decision.

## Migration Plan

1. Add a new EF Core migration that: creates the native Postgres `role` enum type and the new
   `Users` table shape (dropping `UserName`/`Normalized*`/`SecurityStamp`/`ConcurrencyStamp`/
   `EmailConfirmed`/`PhoneNumber*`/`TwoFactorEnabled`/`LockoutEnabled`, adding `Role`, keeping
   `AccessFailedCount`/`LockoutEnd`); renames `AspNetUsers` → `Users`; drops `AspNetRoles`,
   `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`,
   `AspNetUserTokens`.
2. Update `Program.cs` to remove the Identity-store registrations and `SeedRolesAsync` (no role
   rows to seed once `Role` is an enum column, not a table).
3. Local dev: `docker compose down -v` (or drop the `white-label-postgres` volume) before the
   next `docker compose up -d`, since `IsDevelopment()` auto-applies migrations against a fresh
   schema but cannot translate old `AspNetUsers` rows into the new shape.
4. CI/integration tests: Testcontainers spins up a fresh Postgres per run, so no action needed
   there beyond the migration itself.
5. Rollback: revert to the previous migration and redeploy the previous build; since this is a
   schema rename/drop rather than a data transform, there is no forward data to reconcile on
   rollback as long as step 3's volume reset happened only in non-production environments (see
   Open Questions for production).

## Open Questions

- **Does any production environment already have real tenant/user data?** This design assumes
  not (or that recreating it is acceptable). If real users already exist in production, applying
  this migration there needs a data-preserving path first (copy `AspNetUsers` rows into `Users`,
  map each user's single `AspNetUserRoles` entry to the new `Role` column, verify row counts
  match, *then* drop the old tables) — that path isn't designed here and should be scoped as a
  follow-up before this migration ever runs outside local/dev/CI.
