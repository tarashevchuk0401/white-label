# Backend architecture, for a NestJS developer

This backend is a **modular monolith**: one deployable ASP.NET Core app, split into modules that
each own one feature area, layered the same way inside every module. It is *inspired by* Clean
Architecture's dependency rule, but it is **not** a literal Domain/Application/Infrastructure
project split — see "Why not a Clean Architecture project split?" below for why that's a
deliberate choice, not an oversight.

If you know NestJS, almost everything here has a direct analogue. The table below is the fast
path; the sections after it go deeper on the two concepts that don't map 1:1.

## The four layers, and their NestJS equivalents

| This backend | NestJS equivalent | What it does |
|---|---|---|
| **Controller** (`Controllers/*Controller.cs`) | `@Controller()` class + DTOs + a validation pipe | Translates the HTTP request into a service call and the result back into a response. Contains no business logic. |
| **Service** (`Services/*Service.cs`) | `@Injectable()` provider/service | All the business logic. Takes and returns plain values — never `HttpContext`, cookies, or anything HTTP-specific — so it's unit-testable with no web server involved. |
| **Repository** (an `I*Repository`/`I*Store` interface + its `Ef*` implementation) | A repository you write yourself over TypeORM's/Prisma's query builder, rather than calling the ORM directly in a service | Owns the actual database queries for one entity. The *interface* lives with the module (Identity defines `IUserRepository`); the *implementation* lives in `Host` (see below for why). |
| **Entity** (a plain class under a module's `Entities/` folder) | A TypeORM `@Entity()` class, minus the decorators | The domain model. Framework-free — no EF Core attributes on it; EF is told how to map it separately (see `*Configuration.cs` files, the equivalent of a TypeORM `EntitySchema`). |

Dependencies only point inward — Controller → Service → Repository interface → Entity — the same
direction NestJS encourages when you put your TypeORM repository behind an interface instead of
injecting `Repository<User>` straight into a controller.

## Why the repository *interface* and *implementation* live in different projects

This is the one place the analogy needs a diagram. In NestJS you'd typically have one
`UsersModule` that both defines and implements its repository, because `DataSource`/`Connection`
(TypeORM's equivalent of `AppDbContext`) is usually injected freely across modules.

Here, `AppDbContext` (`Host/Persistence/AppDbContext.cs`) has to know about **every** module's
entities at once — EF Core builds one combined model for the whole app. That means only `Host`
(the project that already references every module) is allowed to reference `AppDbContext`. If the
Identity module referenced `AppDbContext` directly, you'd get a circular project reference:
`Host → Identity → Host`.

The fix: each module defines its repository as an **interface** (`IUserRepository`,
`IRefreshTokenStore`, `ITenantRepository`), and `Host` provides the real implementation
(`EfUserRepository`, `EfRefreshTokenStore`, `EfTenantRepository`), wired up in `Program.cs`:

```
Identity module:  IUserRepository  (interface only — no EF Core dependency)
Host:              EfUserRepository : IUserRepository  (the real thing, talks to AppDbContext)
```

**Where to add a new repository method**: add it to the interface in the module
(`src/Modules/<Module>/Repositories/I*.cs`), then implement it in `Host`
(`src/Host/Persistence/Ef*.cs`). The service only ever depends on the interface, so it never needs
to change.

## Why not a Clean Architecture project split?

Textbook Clean Architecture puts Domain, Application, Infrastructure, and Presentation in
*separate projects*, each only depending on the one "inward" of it. This backend doesn't do that,
on purpose:

- **One project per module, not one project per layer.** `WhiteLabel.Modules.Identity` contains
  its own Controllers, Services, Repositories (interfaces), and Entities together — a vertical
  slice per feature, not a horizontal slice per layer. This is closer to how a well-organized
  NestJS app's `src/<feature>/` folders are usually structured than to the classic Clean
  Architecture diagram.
- **A shared `AppDbContext`, not one `DbContext` per module.** All tenant data lives in one
  Postgres database with one schema; every module's entities need to be known to one EF Core
  model so migrations and the tenant query filter (see below) work consistently. Splitting that
  into per-layer projects wouldn't change this constraint — it would just add more project
  boundaries around the same shared database.
- **Per-tenant features are enabled at request time, not at startup.** Every module's services and
  controllers are registered unconditionally for every tenant (`[RequireModule("Name")]` checks
  per request instead) — there's no "assemble a different set of projects per deployment" step
  that a stricter layer split would otherwise support.

In short: the dependency *rule* (inner layers don't know about outer ones) is followed — a
Service never references a Controller, a Repository interface never references EF Core — but the
*packaging* favors one cohesive module per feature over one project per architectural layer. If
this app grows enough that a module's internals genuinely need their own Domain/Application split
(e.g. complex business rules worth isolating from any persistence concern), that's a decision to
make per-module, not a wholesale restructuring of the whole solution.

## The `Role` enum and `RoleNames` constants

`Role` (`Modules/Identity/Entities/Role.cs`) is a real C# enum, mapped to a native Postgres enum
column (`SELECT * FROM "Users"` shows `Member`/`Admin` directly, not `0`/`1`). Every read and
write of a user's role uses this enum.

The one exception is `[Authorize(Roles = "Admin")]`: C# attributes can only take compile-time
constant values, and an enum member isn't one. `RoleNames.Admin`/`RoleNames.Member` are
`nameof(Role.Admin)`-equivalent string constants that exist **only** so `[Authorize(Roles = ...)]`
has something it's allowed to accept. If you ever see `RoleNames` used anywhere other than an
`[Authorize]` attribute, that's a sign it should be using `Role` instead.

## Multi-tenancy, briefly

One schema serves every tenant. An entity implementing `ITenantScoped` (or inheriting
`TenantEntity`) automatically gets a `TenantId` column and a global EF Core query filter — so a
query like `userRepository.FindByEmailAsync(email)` only ever sees the current tenant's rows,
without every repository method needing to filter by tenant explicitly. See `CLAUDE.md`'s
Multi-tenancy section for how the current tenant is resolved per request.
