# Proposal

## Why

The app has never been deployed to Azure. `infra/` already holds Bicep for App Service + Static
Web Apps + Postgres Flexible Server + ACR + Key Vault + Log Analytics, and `deploy.yml` already
wires them into a GitHub Actions pipeline — but no one has run it end-to-end from a fresh
subscription, and three concrete gaps would make the first deploy fail or silently misbehave even
if the pipeline runs green:

1. `deploy.yml`'s `az deployment group create` step never passes `corsAllowedOrigin`, and
   `main.parameters.dev.json` doesn't set it either, so it defaults to `''` — the deployed API's
   CORS policy would allow no origin at all, and the Static Web App's requests would be blocked
   by the browser.
2. `frontend/src/environments/environment.ts` hardcodes `apiBaseUrl: ''` with a comment that
   describes a runtime `assets/env.json` config loader that was never actually built. A relative,
   empty `apiBaseUrl` means the production build only works when the frontend and API share an
   origin — which they don't here, the API and the Static Web App end up on different Azure
   hostnames. Every API call from the deployed frontend would resolve against the Static Web
   App's own domain and 404.
3. `infra/README.md`'s one-time setup grants the GitHub Actions service principal only the
   `Contributor` role on the resource group. `keyVault.bicep` sets `enableRbacAuthorization: true`,
   so reading a secret's *value* (what `deploy.yml`'s "Apply database migrations" step does via
   `az keyvault secret show`) is a data-plane action — `Contributor` is a management-plane role
   and grants none. That step would fail with a 403 the first time it runs, not just degrade
   gracefully.

This change produces the one-time setup + deploy runbook the user needs to actually get the app
live, fixes the three gaps above so following that runbook results in a working deployment, and
confirms the existing SKUs are the cheapest viable choice for a proof-of-concept (not production)
deployment.

Decisions made with the user before writing this proposal (one later revised — see below):
- Reuse the existing Bicep + GitHub Actions pipeline's overall shape (Bicep-driven infra, GitHub
  Actions deploy, Postgres Flexible Server, Static Web App, ACR, Key Vault, Log Analytics) — no
  broader CI/CD redesign.
- **Revised.** The API's compute was first kept on the existing App Service **B1** plan. The user
  then asked whether this could be made free, specifically via the App Service **F1** (Free) tier.
  It turns out F1 isn't viable at all for this app: Azure's Free/Shared App Service tiers are
  Windows-only and don't support Linux containers, which is how this API is deployed — B1 was
  already the cheapest tier compatible with that, not an arbitrary pick. Once that was clear, the
  user chose to switch the API's compute to **Azure Container Apps (Consumption plan,
  scale-to-zero)** instead, to get close to $0/month rather than accept B1's ~$13/mo floor. This
  proposal and the rest of the planning artifacts reflect that switch.
- No custom domain for now. The known consequence (documented in `infra/README.md`) is accepted
  for this POC: the refresh-token cookie is `SameSite=Strict`, so silent session refresh across
  the API's and the Static Web App's different default hostnames will not work. Users will simply
  be prompted to log in again once the 15-minute access token expires — no cookie-relaxation or
  custom-domain work is in scope.
- The user does not yet have an Azure subscription; the guide must include account/subscription
  creation (Azure's free account / trial credit) before the infra steps.

## What Changes

- Add a step-by-step deployment guide (new doc) covering, in order: creating an Azure account and
  subscription, one-time setup (resource group, OIDC federated-credential app registration, repo
  variables/secrets — per `infra/README.md`), triggering the pipeline, and verifying the live
  deployment (API health, frontend loads, register/login round-trip, accepting the known
  re-login-after-15-min limitation and the new cold-start-after-idle limitation below).
- Replace `infra/modules/appServicePlan.bicep` and `appService.bicep` with a Container Apps
  Environment + Container App (Consumption plan, `minReplicas: 0`), wired into `main.bicep` in
  place of the App Service modules. Add the Log Analytics workspace outputs
  (`customerId`/shared key) `observability.bicep` doesn't currently expose, since the Container
  Apps Environment needs them. Secret delivery moves from the App Service `@Microsoft.KeyVault(...)`
  app-setting syntax to Container Apps' own `secrets[].keyVaultUrl` + managed-identity mechanism.
- Fix `deploy.yml`'s CORS wiring the same way as before, just retargeted: after "Deploy
  infrastructure" captures the Static Web App's hostname, add a step that runs `az containerapp
  update --set-env-vars Cors__AllowedOrigins__0=https://<hostname>` (replacing the originally
  planned `az webapp config appsettings set` call). Also replace the "Update App Service container
  tag" step with the Container Apps equivalent (`az containerapp update --image ...`).
- Fix `frontend/environment.ts` (production), but not with a hardcoded hostname as originally
  planned: Container Apps' public FQDN includes a random, environment-assigned subdomain segment
  that isn't known until the Container Apps Environment is created, so it can't be a commit-time
  constant the way an App Service hostname could. Instead, `environment.ts` ships with a literal
  placeholder token, `deploy.yml` captures the Container App's FQDN as a step output (the same
  pattern already used for the Static Web App hostname), and a new step substitutes the real FQDN
  into that file immediately before `npm run build` runs. Still no runtime `assets/env.json`
  loader — this keeps the fix at build time, just resolved in CI instead of in the repo.
- Document the cost breakdown in the guide: Container Apps Consumption's free monthly grant (180k
  vCPU-seconds, 360k GiB-seconds, 2M requests) likely covers all POC traffic, versus Postgres
  Burstable B1ms (~$12–15/mo, unavoidable — no free managed-Postgres tier), Static Web App Free
  ($0), Basic ACR (~$5/mo), Key Vault and Log Analytics/App Insights (both negligible at this
  scale) — so you can see the estimated monthly cost before deploying, and the cheaper
  alternatives considered and rejected (including why App Service F1 doesn't work at all).
- Note the Azure-wide uniqueness requirement on Azure-assigned hostnames in general (Container App
  FQDNs are assigned a random suffix precisely to sidestep this, but the Static Web App's
  `*.azurestaticapps.net` hostname is still name-derived): `namePrefix` (`wl-dev`) is not
  guaranteed unique across all Azure customers for name-derived resources, so the guide calls out
  what to do (pick a different `environmentName`) if resource creation fails with a name-conflict
  error.
- Fix `infra/README.md`'s one-time setup to additionally grant the GitHub Actions service
  principal the **Key Vault Secrets User** role, scoped to the Key Vault. This is unrelated to the
  compute switch — it's needed regardless of whether the API runs on App Service or Container Apps,
  because it's the CI identity (not the API's own identity) that needs to read the migration
  connection string during `deploy.yml`'s "Apply database migrations" step. The new Container
  App's own managed identity gets its own Key Vault Secrets User grant directly in Bicep (so the
  *running app* can resolve its Key-Vault-referenced secrets), separate from this CI grant.

## Capabilities

### New Capabilities
- `azure-poc-deployment`: the requirement that this app can be deployed to Azure as a working,
  cheaply-hosted proof-of-concept via a documented, repeatable procedure — covering the one-time
  account/infra setup, the deploy pipeline producing a frontend that can actually reach its API
  (CORS + API base URL correctly wired), and the accepted session-refresh limitation without a
  custom domain.

### Modified Capabilities
(none — `user-authentication`'s behavior is unchanged; only the frontend's build-time API origin
and the API's CORS configuration are being corrected to match the already-specified behavior of
talking to each other)

## Impact

- `infra/main.bicep`, `infra/modules/appServicePlan.bicep`, `infra/modules/appService.bicep`:
  removed and replaced with Container Apps Environment + Container App modules.
- `infra/modules/observability.bicep`: new outputs for the Log Analytics workspace the Container
  Apps Environment needs.
- `.github/workflows/deploy.yml`: CORS origin wiring, container image update, and a new
  FQDN-capture + frontend placeholder-substitution step, all retargeted at Container Apps.
- `frontend/src/environments/environment.ts`: placeholder API base URL token, resolved by CI at
  build time instead of committed as a literal value.
- `infra/README.md`: additional Key Vault RBAC role-assignment step for the CI service principal.
- New deployment guide doc (location decided in design.md).
- No application behavior, database schema, or API contract changes.
- Postgres, Static Web App, ACR, and Key Vault SKUs/resources unchanged; only the API's compute
  resource type changes.
