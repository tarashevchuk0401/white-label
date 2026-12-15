# Phase 0 Research: Interactive API Documentation Explorer

## 1. Interactive UI library

**Decision (revised)**: `Swashbuckle.AspNetCore.SwaggerUI`, mapped via
`app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "WhiteLabel.Host v1"))`
on top of the document already produced by the existing `Microsoft.AspNetCore.OpenApi`
(`AddOpenApi()`/`MapOpenApi()`).

**Revision note**: The original decision below (Scalar) was implemented first and worked, but the
user explicitly asked for the classic Swagger UI look because it's the one they're familiar with.
Note this is the UI-only package (`Swashbuckle.AspNetCore.SwaggerUI`), not the full
`Swashbuckle.AspNetCore` bundle that includes Swashbuckle's own generator — so the "one source of
truth" rationale below still holds: `UseSwaggerUI` just points at the existing
`/openapi/v1.json`, no second generator is introduced.

**Original rationale (Scalar)**: The backend already has a single, working OpenAPI document
generator (`Microsoft.AspNetCore.OpenApi`, confirmed producing `/openapi/v1.json` today). Scalar
consumes that document directly — it needs one line of registration and one
`app.MapScalarApiReference()` call, requires no second spec-generation pipeline, and supports "try
it out" execution plus an "Authorize"-style bearer-token field driven by the document's own
`securitySchemes`. This keeps FR-005 ("one source of truth, no drift") trivially true: there is
still exactly one generator. Superseded per the revision note above, but the same reasoning is why
`Swashbuckle.AspNetCore.SwaggerUI` (UI-only) was chosen over the full `Swashbuckle.AspNetCore`
bundle once the UI choice itself changed.

**Alternatives considered**:
- `Swashbuckle.AspNetCore` (full bundle, includes its own Swagger generator *and* `swagger-ui`
  page) — would mean running two document generators side by side, or ripping out
  `Microsoft.AspNetCore.OpenApi` entirely to replace it. Avoided by using the UI-only
  `Swashbuckle.AspNetCore.SwaggerUI` package instead, which has no generator of its own.
- `NSwag` — heavier, and oriented more toward client-SDK code generation than toward a small,
  dev-only "browse and try it out" page; no part of this feature needs SDK generation.

## 2. Exposing bearer auth in the generated document

**Decision**: Add an `IOpenApiDocumentTransformer` (`BearerSecuritySchemeTransformer`) registered
via `builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>())`.
It adds an `http`/`bearer` security scheme component to the document and marks it as a
document-level security requirement. Swagger UI reads that scheme and renders an "Authorize"
button where a developer pastes an access token; "try it out" then sends it as the `Authorization`
header.

**Rationale**: This is the pattern ASP.NET Core's own OpenAPI document-transformer extension point
is designed for — auth metadata stays declared next to the document-generation pipeline, not
hand-maintained inside UI configuration. Because only `POST /api/auth/logout` currently calls
`.RequireAuthorization()`, a single document-level security scheme (rather than a more granular
per-operation transformer) is sufficient for today's endpoint set and is the simpler option
consistent with YAGNI; a per-operation transformer can be added later if/when more protected
endpoints exist, without changing this scheme's shape.

**Alternatives considered**:
- Hardcoding the security scheme directly in the UI's own configuration instead of in the OpenAPI
  document — rejected because it duplicates information the document should already carry and
  could drift from which endpoints are actually protected (violates FR-005's intent).

## 3. Per-endpoint summaries and response types

**Decision**: Add `.WithSummary(...)` and `.WithDescription(...)` calls (plus `.Produces<T>()` /
`.ProducesProblem()` only where the handler's return type isn't already fully inferable) directly
at each `MapPost`/`MapGet` call site in `IdentityModule.MapEndpoints` and
`DevEndpoints.MapDevEndpoints`.

**Rationale**: Minimal API endpoint metadata (parameters, request/response schemas) is already
inferred by `Microsoft.AspNetCore.OpenApi` from the C# handler signatures — confirmed by the
existing `/openapi/v1.json` output already describing `/api/dev/tenants`'s request body. The only
gap is human-readable text (FR-002, FR-006), which is a small, local, additive change at each
existing call site — no new abstraction needed.

**Alternatives considered**:
- XML doc comments + `<GenerateDocumentationFile>` (which `Microsoft.AspNetCore.OpenApi` can source
  summaries from) — rejected for this feature: it requires a project-wide MSBuild toggle and
  surfaces `CS1591`-style missing-doc-comment warnings across the whole Host project for an
  unrelated reason, whereas `.WithSummary()` is scoped to exactly the endpoints this feature
  touches and matches the call-site style already used in `IdentityModule.MapEndpoints`.

## 4. Dev-only gating

**Decision**: Call `app.UseSwaggerUI(...)` inside the existing
`if (app.Environment.IsDevelopment())` block in `Program.cs`, immediately after the existing
`app.MapOpenApi()` call.

**Rationale**: `MapOpenApi()` and `MapDevEndpoints()` already use exactly this gate for the same
reason (constitution Principle VI: dev-only conveniences must not be reachable in any deployed
environment). No new gating mechanism is needed or wanted.

**Alternatives considered**: A separate feature flag / config switch — rejected as redundant;
`IsDevelopment()` is already the established mechanism for this exact class of local-only surface
in this codebase.

## Outcome

All unknowns resolved; no `NEEDS CLARIFICATION` markers remain. Ready for Phase 1.
