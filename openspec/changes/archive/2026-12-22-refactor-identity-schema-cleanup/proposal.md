# Proposal

## Why

The Identity module's schema comes almost entirely from ASP.NET Core Identity's generic defaults
(`IdentityDbContext`/`UserManager`/`SignInManager`/`RoleManager`), which model things this app
never uses — multiple roles per user, external logins, claims, 2FA tokens — and duplicate
case-sensitive columns (`NormalizedUserName`/`NormalizedEmail`) purely so lookups can be
case-insensitive. The result is seven `AspNet*` tables for what is, in practice, one user table
with a password and a single role, and generic naming (`AspNetUsers`) that reads as framework
boilerplate rather than this app's own data. Login/registration email matching and tenant-slug
resolution are also case-sensitive today, which is surprising behavior for identifiers users type
by hand (emails, subdomains).

## What Changes

- Replace ASP.NET Core Identity's generic EF store (`IdentityDbContext`, `UserManager`,
  `SignInManager`, `RoleManager`) with the app's own plain `ApplicationUser` entity and a
  `IUserRepository` the Identity module defines and Host implements — the same pattern already
  used for `ITenantRepository`/`IRefreshTokenStore`. **BREAKING** (data layer only): the
  `/api/auth/register|login|refresh|logout` request/response contracts are unchanged, but the
  underlying tables are not compatible with the old shape — existing dev/test databases must be
  recreated from the new migration, not upgraded in place.
- Drop `AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims`, `AspNetUserClaims`,
  `AspNetUserLogins`, `AspNetUserTokens` entirely — multi-role, external-login, claims, and token
  support this app never exercises (confirmed: no code references `UserClaim`, `UserLogin`,
  `UserToken`, external login, 2FA, or password-reset/email-confirmation tokens anywhere outside
  the generated migrations).
- Rename `AspNetUsers` → `Users`.
- Replace the multi-role model (`AspNetRoles` + join table) with a single `Role` enum column
  (`Member`, `Admin`) directly on `Users`, mapped to a native Postgres enum type. **BREAKING**:
  a user can no longer hold more than one role — matches how the app actually assigns roles today
  (`AddToRoleAsync` is only ever called once, at registration).
- Drop columns Identity carries regardless of use: `NormalizedUserName`, `NormalizedEmail`,
  `NormalizedName`, `UserName` (redundant with `Email`, merged into it), `SecurityStamp`,
  `ConcurrencyStamp`, `EmailConfirmed`, `PhoneNumber`, `PhoneNumberConfirmed`, `TwoFactorEnabled`,
  `LockoutEnabled`.
- Keep `AccessFailedCount` and `LockoutEnd` — the only two columns actually driving the existing
  failed-login lockout behavior (`CheckPasswordSignInAsync(..., lockoutOnFailure: true)`) —
  reimplemented directly in `IUserRepository`/`AuthService` instead of through `SignInManager`,
  preserving the same lockout policy (5 failed attempts, 5-minute lockout — Identity's defaults,
  made explicit in code/config instead of implicit).
- Make login email lookup, registration email uniqueness, and tenant-slug resolution
  (subdomain / dev `X-Tenant-Id` header / `?tenant=` query) case-insensitive, by lowercasing the
  value once at the point of write and once at the point of lookup — no database collation
  extension required. **BREAKING** if any existing seeded/test data relies on mixed-case
  uniqueness.
- Add a backend architecture doc explaining the current modular-monolith / layered-per-module
  structure in Clean Architecture and NestJS terms (what plays the role of a Nest module,
  controller, provider, repository), and why it's deliberately not a literal
  Domain/Application/Infrastructure project split (see `CLAUDE.md`'s existing rationale on the
  shared `AppDbContext`).
- Light folder tidy-up inside `Modules/Identity`: move entity classes into `Entities/` and
  repository interfaces into `Repositories/`, matching the module's existing `Controllers/` and
  `Services/` convention.

## Capabilities

### New Capabilities
- `user-authentication`: register/login/refresh/logout behavior for the Identity module,
  including case-insensitive email matching, single-role-per-user, and failed-login lockout.
- `tenant-resolution`: how a tenant is resolved from a request (subdomain, dev header/query
  param) before authentication, including case-insensitive slug matching.

### Modified Capabilities
_None — no existing `openspec/specs` capability currently documents authentication or tenant
resolution behavior; both are introduced fresh by this change._

## Impact

- `backend/src/Modules/Identity/**` — `ApplicationUser`, `ApplicationRole` (removed), `AppRoles`
  (removed, replaced by a `Role` enum), `AuthService`, `TokenService`, new `IUserRepository`.
- `backend/src/Host/Persistence/**` — `AppDbContext` (no longer an `IdentityDbContext`), new
  `EfUserRepository`, updated `EfTenantRepository`.
- `backend/src/Host/Program.cs` — removes `AddIdentityCore`/`AddRoles`/`AddSignInManager`/
  `AddEntityFrameworkStores`/`AddDefaultTokenProviders` and the `SeedRolesAsync` step.
- `backend/src/SharedKernel/Multitenancy/TenantResolutionMiddleware.cs` — lowercases slug lookups.
- New EF Core migration (schema is not upgrade-compatible with the current one; local/dev/test
  Postgres volumes must be recreated).
- Tests: `WhiteLabel.Modules.Identity.Tests` (`AuthServiceTests`, new repository tests),
  `WhiteLabel.Host.IntegrationTests` (`AuthEndpointsTests`, `WhiteLabelApiFactory`,
  `EfTenantRepositoryTests`).
- No changes to `/api/auth/*` request/response shapes, JWT claims, cookies, or any frontend code.
