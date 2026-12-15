# Implementation Plan: Interactive API Documentation Explorer

**Branch**: `001-api-docs-explorer` | **Date**: 2026-12-15 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-api-docs-explorer/spec.md`

## Summary

Add a browsable, interactive API documentation page backed by the backend's existing
auto-generated OpenAPI document, so a developer can see every endpoint's shape and execute real
requests (including authenticated ones) against a local instance without a separate HTTP client.
Backend already calls `AddOpenApi()`/`MapOpenApi()` (`backend/src/Host/Program.cs`), gated behind
`IsDevelopment()` — this feature adds a UI on top of that existing document, fills in the
human-readable summaries the document is currently missing, and adds a bearer-auth security scheme
so protected endpoints can be exercised from the page. README gets a pointer to the page's URL.

## Technical Context

**Language/Version**: C# / .NET 10 (backend only — no frontend changes)

**Primary Dependencies**: `Microsoft.AspNetCore.OpenApi` (already referenced in
`WhiteLabel.Host.csproj`, generates the document); new `Swashbuckle.AspNetCore.SwaggerUI` package
(UI-only — no generator of its own; renders the classic Swagger UI from the document already
produced above)

**Storage**: N/A — no new persistence; no new entities

**Testing**: `dotnet test tests/WhiteLabel.Host.IntegrationTests` (xUnit + Shouldly,
Testcontainers-backed) — the only existing seam that exercises anything mapped inside
`Program.cs`'s `IsDevelopment()` block (that block also runs the real EF migration against the
Testcontainers Postgres instance, which is why `MapOpenApi()`/`MapDevEndpoints()` are already only
reachable from that tier today). No new `WhiteLabel.Host.UnitTests` project — one doesn't exist,
and inventing one just to avoid Docker would fight the existing dev-gating architecture rather
than fit it. No Playwright E2E coverage needed; this is a dev-only tooling surface, not a
tenant-facing flow (Principle III: test tier should match blast radius).

**Target Platform**: Existing ASP.NET Core process (`backend/src/Host`), viewed in a browser

**Project Type**: Web service — extends the Host composition root and two existing modules'
endpoint registrations; no new feature module

**Performance Goals**: N/A — negligible, dev-only overhead

**Constraints**: Must remain unreachable outside `IsDevelopment()` (FR-007, constitution
Principle VI); must not introduce a second OpenAPI document generator running alongside
`Microsoft.AspNetCore.OpenApi` (FR-005 — one source of truth, no drift)

**Scale/Scope**: Single backend process; today's six endpoints (`POST /api/auth/register`,
`/login`, `/refresh`, `/logout`, `GET /api/tenant-config`, `POST /api/dev/tenants`); touches
`Program.cs`, `IdentityModule.MapEndpoints`, `DevEndpoints.MapDevEndpoints`, and `README.md`

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Module Boundaries via Composition Root | No new module needed; changes live in Host (composition root) and in each existing module's own `MapEndpoints`, which is exactly where endpoint-level annotations belong. No module gains a reference to Host. | PASS |
| II. Tenant Isolation Is Non-Negotiable | No tenant-scoped entities touched; feature adds no database access. | PASS (N/A) |
| III. Test Coverage Before Merge | New logic (document transformer, annotations) gets a unit test verifying the OpenAPI document builds and lists the expected paths/security scheme; no Testcontainers/Playwright needed — change doesn't touch tenant resolution, migrations, module wiring, or the auth token flow itself. | PASS |
| IV. Auth & Secret Handling | Feature does not change how access/refresh tokens are issued, stored, or transmitted. The UI's "paste a bearer token" field only sets an `Authorization` header on requests made from that browser tab — it reads no token storage and introduces no new token path. | PASS |
| V. Runtime Theming & Pluggability | N/A — not tenant-facing, not themed, not gated by `EnabledModules`. | PASS (N/A) |
| VI. Dev/Prod Parity | UI and document stay mapped only inside the existing `if (app.Environment.IsDevelopment())` block in `Program.cs`, alongside `MapOpenApi()` and `MapDevEndpoints()` — same pattern, no new gating mechanism. | PASS |

No violations. **Complexity Tracking section is not needed.**

## Project Structure

### Documentation (this feature)

```text
specs/001-api-docs-explorer/
├── plan.md              # This file
├── research.md          # Phase 0 output
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   └── endpoint-annotations.md
└── tasks.md             # Phase 2 output (/speckit-tasks — not created by this command)
```

### Source Code (repository root)

```text
backend/
├── src/
│   ├── Host/
│   │   ├── Program.cs                         # add UseSwaggerUI(...) pointed at /openapi/v1.json, inside the existing IsDevelopment() block, next to MapOpenApi()
│   │   ├── WhiteLabel.Host.csproj              # add Swashbuckle.AspNetCore.SwaggerUI PackageReference
│   │   └── OpenApi/
│   │       └── BearerSecuritySchemeTransformer.cs   # new: IOpenApiDocumentTransformer adding the bearer scheme
│   └── Modules/
│       └── Identity/
│           └── IdentityModule.cs               # add .WithSummary()/.WithDescription() to each MapPost/MapGet call
├── tests/
│   └── WhiteLabel.Host.IntegrationTests/
│       └── OpenApiDocumentTests.cs             # new: via WhiteLabelApiFactory, asserts the generated document lists expected paths/summaries + security scheme, and that it's unmapped outside Development
README.md                                       # add the local Swagger UI URL next to the existing dev-tenant-seeding snippet
```

**Structure Decision**: This is a backend-only addition inside the existing modular-monolith
layout described in `CLAUDE.md` — Host remains the only place that wires the UI/document mapping
(Principle I), and the annotation work lives inside each endpoint's owning module
(`IdentityModule`) and `DevEndpoints`, not in a new module. No frontend change; no new feature
module; no `Option 2/3` scaffolding applies beyond what already exists.

## Complexity Tracking

*No entries — Constitution Check reported no violations.*
