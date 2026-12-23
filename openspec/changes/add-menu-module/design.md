# Design

## Context

See `proposal.md` - Why/What Changes. This is a new feature module, built exactly to the pattern
`CLAUDE.md` and `backend/ARCHITECTURE.md` describe for "a future feature module": its own class
library under `src/Modules/Menu`, four layers (Controllers → Services → Repository interfaces →
Entities), entities inheriting `TenantEntity`, repository implementations living in `Host` against
the shared `AppDbContext`, and gating via `[RequireModule("Menu")]`. There is no precedent in this
codebase yet for a module with two related entities (a parent/child relationship) or for CRUD
beyond Identity's auth flows, so this design focuses on the decisions that pattern doesn't already
answer for us.

## Goals / Non-Goals

**Goals:**
- Full CRUD for `MenuCategory` and `MenuDish`, scoped per tenant: reads are public, writes are
  admin-only.
- A sensible, deterministic default `ImageUrl` when a dish is created without one.
- Referential integrity between dish and category enforced at the service layer (not just left to
  the database to reject).

**Non-Goals:**
- No category ordering/display-rank, dish tags/allergens, or multi-image support — not requested;
  adding fields later is a backward-compatible migration, not a reason to speculate now.
- No image upload/storage — `ImageUrl` is just a string field; whatever admin tool is built against
  this API is responsible for however it lets an admin set a real image URL.
- No frontend changes of any kind (routes, guards, services) — explicitly out of scope per the
  user's request.
- No rate limiting, caching, or pagination on the now-public read endpoints — not requested, and no
  different in kind from the existing anonymous `GET /api/tenant-config` endpoint.

## Decisions

### Two entities, two repositories, two services, two controllers
`MenuCategory` and `MenuDish` are modeled as separate `TenantEntity`-derived entities rather than
one entity with an optional "is this a category row" flag, or a single merged service, because
they have genuinely different lifecycles and field sets (a category is just a name; a dish carries
pricing/availability/media). This mirrors the Controller/Service/Repository-per-concern style
already used for `AuthService`/`TenantConfigService` living side-by-side in Identity rather than
one god-service — `IMenuCategoryService`/`IMenuCategoryRepository` and
`IMenuDishService`/`IMenuDishRepository`, each with their own `Ef*` implementation in Host.

`MenuDishService` depends on `IMenuCategoryRepository` (read-only use) to validate a referenced
`MenuCategoryId` exists before create/update — the same cross-repository dependency shape the
`RequireModule` design doc implies for one module's internals once it grows past a single entity.

### Category deletion cascades to its dishes
Deleting a `MenuCategory` deletes every `MenuDish` that belongs to it in the same operation — no
conflict check, no separate step to empty the category first. The FK is mapped
`OnDelete(DeleteBehavior.Cascade)`, so Postgres itself removes the dependent dish rows; the service
issues one `DbSet<MenuCategory>.Remove(category)` and lets the database cascade, rather than
looping over dishes in application code. Alternative considered: block deletion with
`409 Conflict` while the category still has dishes (safer — no silent data loss) — rejected per
explicit product decision: the admin-only surface being built against this API should own
confirming a destructive delete (e.g. a confirmation dialog), not this API.

### Default `ImageUrl` is a deterministic placeholder, not a hardcoded single URL
When `CreateMenuDishRequest.ImageUrl` is null/empty, the service assigns
`https://picsum.photos/seed/{dishId}/640/480` (Picsum's seeded endpoint, which always returns the
same image for the same seed). Alternative considered: one fixed placeholder URL for every dish —
rejected because every dish would render the literal same image, which defeats the purpose of
having a default at all; a seeded-random image per dish is what "random default image url" in the
request most plausibly means, while staying reproducible (no external API call needed at request
time — it's just string formatting; Picsum resolves it lazily whenever something actually renders
the `<img>`). `ImageUrl` is still a plain non-nullable string on the entity (never null after
creation) and updatable afterward like any other field, including back to a different
caller-supplied placeholder.

### Validation stays minimal, matching the rest of the backend
No DataAnnotations/FluentValidation exists anywhere in this backend today (`UpdateTenantConfigRequest`
is explicit that "no validation is applied to any field"). This change follows the same convention:
`Name` fields are required strings (enforced via EF `IsRequired()` + non-nullable `required` C#
properties, the same mechanism `ApplicationUser.Email` uses) but their *content* isn't validated
(no length/format checks). `Price` and `WeightGrams` are stored as given, including zero or
negative values — out of scope to guard against for the same reason `UpdateTenantConfigRequest`
doesn't validate color/font strings: this is an internal admin tool, not a public-facing form, and
the request didn't ask for field-level validation rules. The one check that *is* enforced,
because it's a referential-integrity concern rather than a content-validation one, is that a
dish's `MenuCategoryId` must reference a category belonging to the same tenant (`400 Bad Request`
if not — reuses the same `Set<MenuCategory>()` query, which the tenant global query filter already
scopes).

### Route shape: two flat resource controllers, not nested routes
`GET/POST /api/menu/categories`, `GET/PUT/DELETE /api/menu/categories/{id}`,
`GET/POST /api/menu/dishes` (list accepts an optional `?categoryId=` filter),
`GET/PUT/DELETE /api/menu/dishes/{id}`. Alternative considered: nesting dishes under
`/api/menu/categories/{categoryId}/dishes` — rejected because it would make moving a dish between
categories (a `PUT` that changes `MenuCategoryId`) awkward to route, and because a flat
`/api/menu/dishes?categoryId=` is simpler for a future admin UI that needs to list/search dishes
without caring which category they're in.

### `[RequireModule("Menu")]` on both controllers; `[Authorize(Roles = RoleNames.Admin)]` only on write actions
`[RequireModule("Menu")]` stays at the controller level — tenant feature-gating applies to every
request regardless of who's calling, same as every other future module per `CLAUDE.md`'s
Multi-tenancy section. `[Authorize(Roles = RoleNames.Admin)]`, however, moves to just the
create/update/delete actions; the `GET` actions carry `[AllowAnonymous]` instead. This is the same
per-action split `AuthController` already uses between `GetTenantConfig` (`[AllowAnonymous]`) and
`UpdateTenantConfig` (`[Authorize(Roles = RoleNames.Admin)]`) — not a new pattern. Anonymous `GET`
requests resolve their tenant the same pre-auth way `GetTenantConfig` and `/api/auth/login` already
do (subdomain in production, `X-Tenant-Id`/`?tenant=` in development) — no middleware changes
needed. A tenant must add `"Menu"` to its `EnabledModules` before any of these endpoints respond
with anything but 404, including the now-public reads — except that an unauthenticated or
non-admin write attempt still gets `401`/`403` regardless of whether the tenant has enabled the
capability: `RequireModuleAttribute` is an `IAsyncActionFilter` (see `CLAUDE.md`'s Architecture
section), and ASP.NET Core always runs authorization filters before action filters, so
`[Authorize(Roles = RoleNames.Admin)]` short-circuits first. This is existing, documented
framework behavior, not something introduced or reordered by this change.

## Risks / Trade-offs

- [No public read endpoint yet] → Acceptable for now since the user is building a separate admin
  surface first; a follow-up change can add anonymous/`[Authorize]`-light read endpoints once a
  customer-facing consumer exists, without touching the write side designed here.
- [Picsum is a third-party image host] → If it's ever unreachable, only the *default* placeholder
  image fails to render for dishes nobody has set a real `ImageUrl` on yet; it never blocks reads,
  writes, or any other functionality — purely cosmetic, and already the admin's cue to upload a
  real image.
- [Cascading category delete is destructive and irreversible — one call can silently wipe out every
  priced dish in a category] → Accepted per explicit product decision; mitigation (e.g. a
  confirmation step) belongs to whatever admin UI is built against this API, not to this backend.
- [Menu reads are now fully public — anyone who knows/guesses a tenant's subdomain can read its
  whole catalog] → Accepted: that's the point of making it public, and it exposes no more than a
  customer would already see on a live menu page.

## Migration Plan

Standard EF Core migration (`dotnet ef migrations add AddMenuModule`, applied automatically in
`IsDevelopment()` the same way every other migration is; production applies it via the existing
`deploy.yml` step). Confirm the generated migration emits `ON DELETE CASCADE` for the
`MenuDish.MenuCategoryId` foreign key, matching the `DeleteBehavior.Cascade` mapping above. No data
backfill needed — these are brand-new, empty tables. No existing tenant
is affected until an operator adds `"Menu"` to that tenant's `EnabledModules`, so this ships
dark by default. Rollback is the standard EF Core `dotnet ef database update <PreviousMigration>`.
