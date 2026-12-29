# Spec Delta

## Purpose

Defines what it means for this app to be deployable to Azure as a working, cheaply-hosted
proof-of-concept: a documented one-time setup procedure, a deploy pipeline that produces a
frontend able to actually reach its API, and clearly stated cost and functional limitations.

## ADDED Requirements

### Requirement: Documented one-time Azure setup
The project SHALL provide a written, ordered procedure for the one-time setup required before the
first deploy: creating an Azure account/subscription, creating the resource group, creating the
OIDC-federated app registration GitHub Actions authenticates as, and configuring the repo
variables (`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`) and secrets
(`POSTGRES_ADMIN_PASSWORD`, `JWT_SECRET`).

#### Scenario: Following the guide from a fresh subscription
- **WHEN** a user with no prior Azure resources follows the setup procedure in order
- **THEN** they end up with a resource group, an app registration with a federated credential
  scoped to this repo, and the repo variables/secrets the deploy pipeline requires, with no step
  left implicit or assumed

#### Scenario: CI identity can read the migration connection string
- **GIVEN** the Key Vault uses RBAC authorization, so a `Contributor` role grant alone does not
  permit reading a secret's value
- **WHEN** the one-time setup procedure finishes
- **THEN** the GitHub Actions service principal also holds the Key Vault Secrets User role on the
  vault, so the pipeline's migration step can read the database connection string it needs

#### Scenario: Resource name collision
- **WHEN** resource creation fails because `wl-<environmentName>-web` is already taken by another
  Azure customer (Static Web App hostnames under `azurestaticapps.net` are name-derived and
  globally unique — unlike the API's Container App hostname, which gets an environment-assigned
  random suffix precisely to avoid this)
- **THEN** the guide documents this failure mode and the fix (choose a different
  `environmentName`)

### Requirement: Deployed frontend can reach its API
Running the existing deploy pipeline SHALL result in a frontend that can successfully call its
API across their two different default Azure hostnames — not just a pipeline that completes
without error.

#### Scenario: CORS allows the deployed frontend's origin
- **WHEN** the deploy pipeline provisions the API and Static Web App in the same run
- **THEN** the API's CORS configuration allows the Static Web App's actual hostname, computed
  within that same deployment, not left at its empty default

#### Scenario: Frontend calls the real API origin
- **WHEN** the production frontend build runs
- **THEN** it issues API requests against the deployed API's hostname rather than a relative path
  resolved against the Static Web App's own domain

### Requirement: Cost and functional limitations are documented upfront
The guide SHALL state the estimated monthly cost of every resource it provisions and the
functional limitations accepted for this proof-of-concept deployment, before the user runs any
command that creates billable resources.

#### Scenario: Cost estimate precedes resource creation
- **WHEN** a user reads the guide top to bottom
- **THEN** they see the per-resource SKU and estimated monthly cost (Container Apps Consumption
  with `minReplicas: 0` — likely covered entirely by its free monthly grant at POC traffic —
  Postgres Flexible Server Burstable B1ms, free-tier Static Web App, Basic Container Registry, Key
  Vault and Log Analytics pay-as-you-go) before the first step that provisions infrastructure

#### Scenario: Session-refresh limitation is stated, not silently hit
- **WHEN** a user deploys without configuring a custom domain
- **THEN** the guide states that the refresh-token cookie will not be sent across the API's and
  frontend's different default hostnames, so a user's session ends when the 15-minute access
  token expires and they must log in again — rather than the user discovering this as an
  unexplained bug

#### Scenario: Cold-start-after-idle limitation is stated, not silently hit
- **WHEN** a user deploys with the API's Container App scaled to zero idle replicas
- **THEN** the guide states that the first request after an idle period will be noticeably slower
  (a cold start, potentially several seconds) rather than the user mistaking it for the app being
  broken

### Requirement: Post-deploy verification
The guide SHALL include steps to verify the deployment succeeded functionally, not just that the
pipeline reported success.

#### Scenario: End-to-end verification after deploy
- **WHEN** a user completes the steps in the verification section
- **THEN** they confirm the API responds over HTTPS, the frontend loads and renders the tenant's
  theme, and a register-then-login round trip succeeds against the deployed API
