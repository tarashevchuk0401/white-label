# Proposal

## Why

Tenants currently have no way to publish a food/service menu through the app — every other
feature module (Identity) is account plumbing, not tenant content. Admins need a backend API to
manage menu categories and the dishes inside them before any admin UI or public-facing menu page
can be built. This change adds that API as a new, per-tenant-gated module, following the existing
modular-monolith pattern (`CLAUDE.md`, `backend/ARCHITECTURE.md`).

## What Changes

- Add a new `Menu` feature module (`backend/src/Modules/Menu`) implementing `IWhiteLabelModule`,
  wired into `Program.cs`'s module array and `AppDbContext`'s configuration-assembly list, the
  same way `IdentityModule` is.
- Add two tenant-scoped entities: `MenuCategory` (a named grouping) and `MenuDish` (belongs to one
  category; `Name`, `Description`, `Price`, `IsAvailable`, `ImageUrl`, `WeightGrams`). Both inherit
  `TenantEntity`, so they're tenant-isolated automatically via the existing global query filter.
- Add full CRUD HTTP endpoints for both entities, gated behind `[RequireModule("Menu")]` (tenant
  must enable `"Menu"` in `EnabledModules`). Reading the catalog (list/get categories and dishes)
  is public — no authentication required, only the tenant resolved for the request. Creating,
  updating, and deleting categories and dishes requires `[Authorize(Roles = RoleNames.Admin)]`.
- Deleting a `MenuCategory` cascades: every `MenuDish` belonging to it is deleted too (DB-level
  `ON DELETE CASCADE`), rather than being blocked while the category still has dishes.
- `ImageUrl` defaults to a deterministic placeholder image URL (seeded by the dish's id) when a
  dish is created without one, per the request to "add some random default image url".
- Add an EF Core migration for the two new tables.
- **No frontend changes** — this is backend-only; the user will build a separate admin surface
  against this API.

## Capabilities

### New Capabilities
- `menu-catalog`: Public viewing and admin management of a tenant's menu categories and the dishes
  within them (public read, admin create/update/delete, cascading category deletes, dish field
  defaults).

### Modified Capabilities
(none — existing module-gating, role, and tenant-isolation mechanisms are reused as-is, not changed)

## Impact

- **New code**: `backend/src/Modules/Menu/**` (entities, EF configurations, repositories
  interfaces, services, controllers, `MenuModule`), `backend/src/Modules/Menu/WhiteLabel.Modules.Menu.csproj`.
- **Host**: `Program.cs` (module array entry + 2 repository DI registrations), `AppDbContext.cs`
  (one more `ApplyConfigurationsFromAssembly` line), new `Ef*` repository implementations under
  `Host/Persistence`, a new EF Core migration, `WhiteLabel.Host.csproj` (new `ProjectReference`).
  `WhiteLabel.slnx` gets the new project added.
  Deployment: a tenant must have `"Menu"` added to its `EnabledModules` list (via the existing
  dev-tenant seeding endpoint or direct DB update) before these endpoints become reachable for it.
- **No changes** to `frontend/**` or `e2e/**`.
