# Contract: Service layer (FR-002, FR-003)

The rule every reviewer should check this migration against: **a controller action body should
read as "parse → call service → map result," nothing else.** Concretely:

## What a Controller action MAY do

- Read route/query/header/body values the framework already bound.
- Read/write cookies and other response headers (research.md §2 — this is the one HTTP-plumbing
  concern explicitly left in the Controller, not the Service).
- Call exactly one service method.
- Map the service's result to a status code / `IActionResult` (`Ok`, `Created`, `Unauthorized`,
  `NotFound`, `BadRequest`, etc.).

## What a Controller action MUST NOT do

- Call `UserManager`/`SignInManager`/`IRefreshTokenStore`/`ITenantRepository`/`ITokenService`
  directly — only a Service may call these.
- Contain an `if` that decides a business outcome (e.g. "is this refresh token reused" or "does
  this tenant resolve") — that decision belongs in the Service; the Controller only reacts to the
  Service's answer.

## What a Service method MAY do

- Call repository interfaces (`ITenantRepository`, `IRefreshTokenStore`) and framework-provided
  Identity APIs (`UserManager`, `SignInManager`) — research.md §5.
- Return plain data (records/DTOs, raw strings, timestamps) or a small result type describing
  success/failure and why.

## What a Service method MUST NOT do

- Reference `HttpContext`, `CookieOptions`, `IResult`, or `IActionResult` in its signature or body
  — these are presentation-layer types; a Service that imports
  `Microsoft.AspNetCore.Http`/`Microsoft.AspNetCore.Mvc` for anything beyond a DTO's own namespace
  has leaked a layer boundary.

## Verification

`AuthServiceTests.cs` / future service tests must be constructible and runnable with **no**
`WebApplicationFactory`, **no** `HttpClient`, and **no** `HttpContext` — if a test needs any of
those to exercise a service method, the method has a presentation-layer dependency that violates
this contract (this is the literal mechanism behind SC-002).
