# Tasks

## 1. Role enum and plain `ApplicationUser` entity

- [x] 1.1 Add `Role` enum (`Member`, `Admin`) under `Modules/Identity/Entities/Role.cs`; add a
      small `RoleNames` (or similar) static class exposing compile-time-constant strings for
      `[Authorize(Roles = ...)]` usage (enum members can't be used directly in attributes) and
      verify it builds.
- [x] 1.2 Rewrite `ApplicationUser` (move to `Modules/Identity/Entities/ApplicationUser.cs`) as a
      plain entity implementing `ITenantScoped` — no longer `IdentityUser<Guid>` — with `Id`,
      `Email`, `PasswordHash`, `Role`, `AccessFailedCount`, `LockoutEnd`, `TenantId`. Delete
      `ApplicationRole.cs` and `AppRoles.cs`. Verify the solution builds (it won't run correctly
      until later tasks rewire the DbContext/services).
- [x] 1.3 Move `RefreshToken.cs`/`RefreshTokenConfiguration.cs` to `Entities/`/`Repositories/`
      (or an `EntityConfigurations/` subfolder alongside, matching whatever convention `Role`/
      `ApplicationUser` end up using) and move `IRefreshTokenStore.cs`/new `IUserRepository.cs`
      to `Repositories/`. Verify the solution builds and `dotnet format --verify-no-changes`
      passes.

## 2. Repository layer and case-insensitive lookups

- [x] 2.1 Define `IUserRepository` in `Modules/Identity/Repositories/` with
      `FindByEmailAsync(string email)`, `FindByIdAsync(Guid id)`, `AddAsync(ApplicationUser)`,
      `SaveChangesAsync()` — email lowercased internally before both storing and comparing.
      Implement `EfUserRepository` in `Host/Persistence/`, registered in `Program.cs` the same
      way `EfTenantRepository`/`EfRefreshTokenStore` are. Verify with a new
      `WhiteLabel.Host.IntegrationTests` test: registering `Jane@Example.com` then looking it up
      via `jane@example.com` finds the same user.
- [x] 2.2 Update `EfTenantRepository.FindBySlugAsync` and `AddAsync` to lowercase the slug on both
      write and lookup; update `TenantResolutionMiddleware`'s subdomain-label and dev
      header/query extraction to lowercase before calling `FindBySlugAsync`. Verify by extending
      `EfTenantRepositoryTests` with a mixed-case slug lookup case, per the
      `tenant-resolution` spec's "Subdomain matches regardless of casing" scenario.
- [x] 2.3 Update `DevTenantService`/`DevTenantsController` only if slug normalization needs to be
      visible at that layer (it shouldn't, since `EfTenantRepository.AddAsync` now normalizes) —
      verify by running an e2e-style dev-tenant-seed test with a mixed-case slug and confirming
      resolution works via the lowercase subdomain header. **Confirmed no change needed: both
      call through `ITenantRepository.AddAsync`, which normalizes.** Covered by
      `AuthEndpointsTests`' mixed-case scenario in task 5.2.

## 3. `AuthService`/`AppDbContext`/`Program.cs` rewiring

- [x] 3.1 Rewrite `AuthService` to use `IUserRepository` instead of `UserManager`/
      `SignInManager`: register hashes the password with
      `PasswordHasher<ApplicationUser>.HashPassword`, sets `Role = Role.Member`; login verifies
      with `PasswordHasher<ApplicationUser>.VerifyHashedPassword` and implements the lockout
      check/increment directly (5 failed attempts / 5-minute lockout, per design.md) using
      `AccessFailedCount`/`LockoutEnd`. Verify `AuthServiceTests` (rewritten for the new
      dependencies) covers: successful register/login, duplicate-email registration failure,
      wrong-password login failure, and lockout after 5 failures (per the
      `user-authentication` spec's "Lockout after repeated failures" scenario).
- [x] 3.2 Update `TokenService.CreateAccessToken` to take the user's single `Role` instead of an
      `IEnumerable<string> roles`, emitting one role claim. Update `AuthController`'s
      `[Authorize(Roles = ...)]` usage to the new `RoleNames` constant. Verify
      `TokenServiceTests` covers the token containing exactly one role claim.
- [x] 3.3 Make `AppDbContext` a plain `DbContext` (drop `IdentityDbContext<...>`), remove the
      `NormalizedUserName` index configuration (no longer applicable) and configure
      `ApplicationUser`'s unique `(TenantId, Email)` index instead; add the `Role` enum mapping
      (`HasPostgresEnum<Role>()` + `NpgsqlDataSourceBuilder.MapEnum<Role>()` wiring in
      `Program.cs`). Verify the solution builds and `dotnet build` reports no warnings about the
      removed base class.
- [x] 3.4 Remove `AddIdentityCore`/`AddRoles`/`AddSignInManager`/`AddEntityFrameworkStores`/
      `AddDefaultTokenProviders` and `SeedRolesAsync` from `Program.cs`. Verify the app still
      starts locally (`docker compose up -d` + `dotnet run` against `Host`) and `/api/auth/*`
      endpoints respond as before via a manual register/login smoke test.

## 4. Migration

- [x] 4.1 Generate a new EF Core migration capturing: the `role` Postgres enum type; `Users`
      table (renamed from `AspNetUsers`) with the trimmed column set; dropped `AspNetRoles`/
      `AspNetUserRoles`/`AspNetRoleClaims`/`AspNetUserClaims`/`AspNetUserLogins`/
      `AspNetUserTokens`. Verify `dotnet ef migrations add <Name>` succeeds and the generated
      `Up`/`Down` match design.md's Migration Plan (rename, not drop-and-recreate, for the users
      table where EF supports it).
- [x] 4.2 Verify the migration applies cleanly against a fresh local Postgres (`docker compose
      down -v && docker compose up -d`, then let `IsDevelopment()` auto-migrate, or run
      `dotnet ef database update` manually) and that `WhiteLabel.Host.IntegrationTests` (which
      spin up Postgres via Testcontainers) pass against it.

## 5. Tests

- [x] 5.1 Update `WhiteLabelApiFactory` and any fixture/seed helpers for the new `ApplicationUser`
      shape (no more `UserManager`-based seeding). Verify every existing
      `WhiteLabel.Host.IntegrationTests` test still compiles and passes.
- [x] 5.2 Add/extend `AuthEndpointsTests` for the case-insensitive and single-role scenarios from
      the `user-authentication` spec (mixed-case registration/login, role claim present and
      single-valued, 403 on an Admin-only endpoint for a Member). Verify `dotnet test` passes.
- [x] 5.3 Run the full backend test suite (`dotnet test` and `dotnet test
      tests/WhiteLabel.Host.IntegrationTests`) and confirm no regressions outside the
      intentionally-changed Identity-related tests.

## 6. Documentation

- [x] 6.1 Write `backend/ARCHITECTURE.md`: map `Controllers → Services → Repositories →
      Entities` to NestJS equivalents (Nest controller+DTO/pipe, provider/service, a repository
      you write yourself rather than TypeORM's, a plain domain class) and to Clean
      Architecture's dependency rule; explain why this app is a modular monolith with one
      project per module rather than one project per layer (link to `CLAUDE.md`'s existing
      rationale on the shared `AppDbContext`); explain the `Role` enum / `RoleNames` constant
      split from task 1.1. Verify by having someone unfamiliar with ASP.NET Identity read it and
      correctly describe where to add a new repository method.
- [x] 6.2 Update `CLAUDE.md`'s Architecture/Auth sections to reflect the new `Users` table name,
      the dropped Identity packages/types (`UserManager`/`SignInManager`/`RoleManager`/
      `ApplicationRole` no longer exist), and the `Role` enum. Verify by re-reading the updated
      sections against the actual code (`AuthService`, `Program.cs`, `AppDbContext`) for
      accuracy.

## 7. Production-data gate

- [x] 7.1 Before this migration is ever applied outside local dev/CI, confirm with the user
      whether any production environment already has tenant/user data (see design.md's Open
      Questions). If yes, scope a follow-up data-preserving migration before proceeding; if no,
      proceed with the destructive migration as designed. **Confirmed with user: no production
      data exists yet — proceeding with the destructive migration as designed.**

## Workflow follow-up

- Archive this change once implementation and verification above are complete and reviewed.
- Re-run `openspec validate --strict` on the archived specs to confirm the new
  `user-authentication` and `tenant-resolution` capabilities are well-formed.
