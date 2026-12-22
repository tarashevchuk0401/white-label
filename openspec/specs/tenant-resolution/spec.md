# Tenant Resolution Specification

## Purpose

Defines how a tenant is identified for a request before authentication, including the
case-insensitive slug matching this change introduces.

## Requirements

### Requirement: Subdomain-based tenant resolution in production
For a request whose host has more than two labels (e.g. `acme.whitelabel.app`), the system SHALL
resolve the tenant whose slug matches the first label, case-insensitively.

#### Scenario: Subdomain matches regardless of casing
- **WHEN** a request arrives for host `Acme.whitelabel.app` (or any other casing of the
  registered slug `acme`)
- **THEN** the system resolves the tenant whose slug is `acme`

#### Scenario: No tenant subdomain
- **WHEN** a request's host has two or fewer labels (e.g. a bare domain or `localhost`)
- **THEN** the system resolves no tenant from the host

### Requirement: Development-only explicit tenant selection
In development environments only, the system SHALL additionally accept an explicit tenant
selector via the `X-Tenant-Id` header or `tenant` query parameter, accepting either a tenant id or
a slug, with slug matching case-insensitive.

#### Scenario: Explicit slug selector in development
- **WHEN** a development-environment request carries `X-Tenant-Id: ACME` (or `?tenant=ACME`)
- **THEN** the system resolves the tenant whose slug is `acme`, regardless of the selector's
  casing

#### Scenario: Explicit id selector in development
- **WHEN** a development-environment request carries `X-Tenant-Id` set to a tenant's id
- **THEN** the system resolves that tenant by id

### Requirement: Authenticated requests use the token's tenant claim
Once a request is authenticated, the system SHALL use the tenant id embedded in the access
token's claims as the resolved tenant, regardless of any subdomain or dev selector also present
on the request.

#### Scenario: Token tenant wins over subdomain
- **WHEN** an authenticated request's access token has tenant claim `T1`, and the request's host
  subdomain would otherwise resolve to a different tenant `T2`
- **THEN** the system resolves the tenant as `T1`
