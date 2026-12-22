# Tasks

## 1. Backend data model

- [x] 1.1 Add a `TenantThemeExtras` type (`HeadingFont`, `BodyFont`, `SpacingUnitPx`, all nullable) and a `ThemeExtras` property on `WhiteLabel.SharedKernel.Entities.Tenant`; verify `dotnet build` succeeds
- [x] 1.2 Configure `ThemeExtras` as an EF Core owned JSON column (`OwnsOne(...).ToJson()`) in `TenantConfiguration : IEntityTypeConfiguration<Tenant>`; verify `dotnet build` succeeds and the model builds without EF warnings
- [x] 1.3 Add the EF Core migration for the new column (`dotnet ef migrations add AddTenantThemeExtras --project src/Host/WhiteLabel.Host.csproj --startup-project src/Host/WhiteLabel.Host.csproj`) and verify `dotnet ef database update` applies cleanly against local Postgres

## 2. Backend API surface

- [x] 2.1 Add `HeadingFont`, `BodyFont`, `SpacingUnitPx` to `TenantConfigResponse` (`WhiteLabel.Modules.Identity`); verify `dotnet build` succeeds
- [x] 2.2 Update `TenantConfigService.GetCurrentTenantConfigAsync` to fill `"Roboto"` / `"Roboto"` / `8` per-field when the corresponding `ThemeExtras` value is null; add `TenantConfigServiceTests` (`backend/tests/WhiteLabel.Modules.Identity.Tests`) covering both the all-defaulted case and the all-customized case; verify `dotnet test --filter "FullyQualifiedName~TenantConfigServiceTests"` passes

## 3. Backend dev-tenant seeding

- [x] 3.1 Add optional `HeadingFont`, `BodyFont`, `SpacingUnitPx` to `CreateTenantRequest` and thread them through `IDevTenantService`/`DevTenantService.CreateTenantAsync` into the new `Tenant.ThemeExtras`; verify `dotnet build` succeeds
- [x] 3.2 Extend `DevTenantsControllerTests` (`backend/tests/WhiteLabel.Host.IntegrationTests`) to cover creating a tenant with theme extras set and with them omitted; verify `dotnet test tests/WhiteLabel.Host.IntegrationTests --filter "FullyQualifiedName~DevTenantsControllerTests"` passes (Docker/Testcontainers required)

## 4. Frontend theme model and application

- [x] 4.1 Add `headingFont`, `bodyFont`, `spacingUnitPx` to the `TenantConfig` interface (`frontend/src/app/core/tenant/tenant-config.model.ts`); verify `npm run build` succeeds
- [x] 4.2 In `TenantThemeService.apply()`, set `--font-heading`, `--font-body`, and `--space-unit` (as `${spacingUnitPx}px`) on `document.documentElement`; verify a unit test (new `tenant-theme.service.spec.ts`) asserts all three custom properties are set from a sample `TenantConfig`
- [x] 4.3 In the same method, build a Google Fonts `css2` URL from `headingFont` + `bodyFont` (space -> `+`, each family segment passed through `encodeURIComponent`), and create-or-update a `<link id="tenant-fonts" rel="stylesheet">` with that href; verify a unit test asserts the link's href is built correctly and that calling `apply()` twice with different fonts updates the existing link rather than adding a second one
- [x] 4.4 Remove the static Roboto `<link rel="stylesheet">` from `frontend/src/index.html`, keeping the `fonts.googleapis.com`/`fonts.gstatic.com` `preconnect` tags; verify `npm start` still renders the app with a tenant-selected font visible in the browser dev tools' loaded stylesheets

## 5. Integration verification

- [x] 5.1 Run `npm test` (frontend) and `dotnet test` (backend) and confirm both suites pass end-to-end
- [x] 5.2 Manually verify via `docker compose up -d` + `npm start`: seed a dev tenant via `POST /api/dev/tenants` with custom `headingFont`/`bodyFont`/`spacingUnitPx`, load the app with that tenant selected, and confirm in the browser that the custom fonts are loaded and `--space-unit` is set to the expected value

## Workflow follow-up

- Update `CLAUDE.md`'s Frontend/Theming paragraph to mention fonts and spacing once this lands, if the team wants the condensed architecture doc kept current.
- Archive this change after review.
