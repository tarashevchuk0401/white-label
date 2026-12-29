# Design

## Context

See `proposal.md` - Why for the gaps this change closes, and its "Decisions made with the user"
section for the revision history (App Service B1 → Container Apps Consumption, after F1 turned
out not to be viable). Relevant current state:

- `infra/main.bicep` currently provisions App Service (B1) and an App Service Plan — these are
  being removed — alongside Static Web App (Free), Postgres Flexible Server (Burstable B1ms), a
  Basic Container Registry, a Key Vault with `enableRbacAuthorization: true`, and Log Analytics +
  Application Insights, all namespaced by `namePrefix = 'wl-${environmentName}'`. Only the API's
  compute resource changes in this design; the rest keep their current resource types and SKUs.
- `.github/workflows/deploy.yml` deploys the Bicep, builds/pushes the API image to ACR, retags the
  compute resource's container, runs `dotnet ef database update` against a connection string
  pulled from Key Vault, and pushes the frontend build to the Static Web App — triggered on push
  to `main` (targets `dev`) or via `workflow_dispatch` (`staging`/`prod`).
- `infra/README.md` documents the one-time setup: resource group, OIDC app registration with a
  federated credential, and role assignments at resource-group scope.
- The user decided: reuse the pipeline's overall shape, switch the API's compute to Azure
  Container Apps on the Consumption plan with `minReplicas: 0` (to get close to $0/month), accept
  no custom domain (and therefore accept that silent refresh across origins won't work, and now
  also accept scale-to-zero cold starts), and needs account-creation steps since they don't have
  an Azure subscription yet.

## Goals / Non-Goals

**Goals:**
- A first-time user can go from "no Azure account" to a working deployed POC by following one
  document, in order, with no step requiring Azure knowledge beyond what's spelled out.
- The gaps in `proposal.md` are fixed so the pipeline's success actually implies a working app,
  not just a green pipeline run.
- The guide states cost and limitations before any billable resource is created, and gets as
  close to $0/month as the existing pipeline shape reasonably allows.

**Non-Goals:**
- Any further infra redesign beyond the compute switch (no custom domain, no `SameSite=None`
  relaxation, no VNet integration, no swapping ACR for Docker Hub to shave its ~$5/mo — all
  already decided with the user as separate, deferred questions).
- A runtime `assets/env.json`-style config loader. The `apiBaseUrl` fix is still resolved at build
  time — just by CI substituting a placeholder right before the build runs, rather than a value
  committed to the repo — not by teaching the app to fetch its own config at runtime.
- Hardening for production traffic (autoscale beyond Consumption's own scale-to-zero/up behavior,
  staged rollouts, alerting thresholds) - this is explicitly a POC per the user's request.
- Any change to `staging`/`prod` parameter files; this change only needs the `dev` path to work
  end-to-end, since that's what a first deploy targets.

## Decisions

### Where the guide lives
`docs/deployment/azure-poc-guide.md`. `docs/` already holds `architecture/design/domain/products`
subfolders (per the repo layout); a `deployment` subfolder follows that existing convention rather
than introducing a new top-level location. The guide links to `infra/README.md` for the one-time
setup's command reference rather than duplicating every command, and layers the account-creation
step, the cost table, the verification steps, and the specific fixes in this change on top of it.

### Replacing App Service with Container Apps
`infra/modules/appServicePlan.bicep` and `appService.bicep` are removed. In their place:
- A `Microsoft.App/managedEnvironments` resource (`${namePrefix}-env`), requiring the Log
  Analytics workspace's `customerId` and a shared key - `observability.bicep` needs two new
  outputs (`logAnalyticsCustomerId` and `logAnalyticsSharedKey`, the latter via
  `logAnalytics.listKeys().primarySharedKey`, marked `@secure()` where it's consumed) to supply
  `appLogsConfiguration.logAnalyticsConfiguration`.
- A `Microsoft.App/containerApps` resource (`${namePrefix}-api`) on that environment, with
  `configuration.activeRevisionsMode: 'Single'`, external `ingress` on target port `8080`,
  `template.scale.minReplicas: 0` / `maxReplicas: 1` (one replica is enough for a POC; `0` is what
  makes this close to free), a `SystemAssigned` identity, ACR pull configured via that identity
  (same `AcrPull` role assignment pattern the old `appService.bicep` used), and secrets sourced
  from Key Vault via `secrets: [{ name: ..., keyVaultUrl: ..., identity: 'system' }]` referenced
  by `env: [{ name: ..., secretRef: ... }]` - the Container Apps-native equivalent of the App
  Service `@Microsoft.KeyVault(SecretUri=...)` app-setting syntax, requiring the container app's
  own identity (not just the CI identity) to hold **Key Vault Secrets User** on the vault.
- `main.bicep`'s `appServicePlanSku` parameter is dropped; nothing replaces it; `Consumption` is
  not a SKU you choose, it's the only plan Container Apps charges this way by default.

**Alternatives considered**: Azure Functions (Consumption) - also scales to zero and is free at
this traffic, but rehosting an ASP.NET Core MVC-style API as a Functions app is a materially
bigger rewrite than swapping the compute resource type, and out of proportion for a POC. App
Service F1 - not viable at all: Free/Shared App Service tiers are Windows-only and don't support
Linux containers, which rules it out regardless of cost.

### Fixing the CORS origin without a second deploy
`corsAllowedOrigin` needs the Static Web App's hostname, but that hostname is an output of the
same Bicep deployment that also needs it as an input - a naive reading suggests "deploy once to
learn the hostname, then deploy again to set CORS." That's avoidable because the hostname is
deterministic: `staticWebApp.bicep` names the resource `${namePrefix}-web`, and
`Microsoft.Web/staticSites` default hostnames are `<resource-name>.<region-suffix>.azurestaticapps.net`
only when Azure doesn't need to disambiguate a name collision - which `main.bicep`'s own output
(`staticWebAppHostname`) already surfaces after deployment for exactly this reason.

Rather than precompute the hostname (fragile - depends on matching Azure's region-suffix scheme
exactly) or run a second Bicep deployment, `deploy.yml` deploys once (as today, with
`corsAllowedOrigin` unused), captures `staticWebAppHostname` from that run's outputs, then issues
a lightweight follow-up call against the Container App directly - `az containerapp update
--set-env-vars Cors__AllowedOrigins__0=https://<hostname>` - rather than a second full Bicep
deployment. This is the same shape of fix originally planned for App Service
(`az webapp config appsettings set`), just retargeted at the new compute resource type; the
reasoning carries over unchanged.

**Alternative considered**: predict the hostname via `${namePrefix}-web.azurestaticapps.net`
pattern and pass it as a Bicep parameter in the same single deployment. Rejected - Azure appends a
region-specific subdomain segment to Static Web App hostnames that isn't reliably derivable
client-side, so a predicted value could silently mismatch the real one.

### Fixing `apiBaseUrl`
Unlike an App Service hostname (`<name>.azurewebsites.net`, fully determined by the name chosen at
authoring time), a Container App's public FQDN is
`<app-name>.<environment-assigned-random-suffix>.<region>.azurecontainerapps.io` - the random
suffix is assigned when the Container Apps Environment is created and isn't knowable in advance,
only discoverable afterward (e.g. `az containerapp show --query
properties.configuration.ingress.fqdn`). A commit-time constant is therefore no longer possible.

Instead: `frontend/src/environments/environment.ts` ships with a literal placeholder,
`apiBaseUrl: '__API_BASE_URL__'`. `deploy.yml`'s "Deploy infrastructure" step captures the
Container App's FQDN as a new output (`api_hostname`, read the same way `staticWebAppHostname`
already is), and a new step runs right before "Build frontend" that replaces the placeholder in
`environment.ts` with the real `https://<api_hostname>` value (a plain `sed -i` substitution is
enough - the token is unique and deliberately chosen to be unmistakable if the substitution step
is ever skipped). This keeps the fix at build time, matching the Non-Goals above (still no runtime
config loader) - CI resolves the placeholder instead of the repo carrying a literal value, because
unlike the App Service case, no literal value exists until the environment is created.

**Alternative considered**: build the runtime `env.json` loader the stale original comment
implied. Rejected for the same reason as before - this change only needs `dev` to work end-to-end,
and a CI-time placeholder substitution is simpler than adding new app-bootstrap machinery, even
though the underlying hostname is now dynamic rather than static.

### Fixing the Key Vault role assignment
Add a second `az role assignment create` to `infra/README.md`'s one-time setup, granting the CI
app registration the **Key Vault Secrets User** role (`4633458b-17de-408a-b874-0445c86b69e6`),
scoped to the Key Vault resource (narrower than the existing resource-group-scoped `Contributor`
grant, and sufficient - the migration step only ever reads one secret). This is unrelated to the
compute switch: it's the CI identity reading a secret during the pipeline's migration step, not
the running app. The Container App's *own* managed identity needs the same role, but that grant is
provisioned directly in Bicep (see "Replacing App Service with Container Apps" above), not as a
manual one-time-setup step - unlike the App Service version of this design, which doesn't need
updating here since the CI-identity grant was always separate from the API's own identity.

## Risks / Trade-offs

- [Consumption plan with `minReplicas: 0` means every request after an idle period (not just
  after a deploy) pays a cold start - likely several seconds to pull the image and start the
  container] → This is the direct cost of getting close to $0/month; the user chose it knowingly
  once F1 turned out not to be viable. Documented in the guide as a stated limitation (new spec
  scenario), not mitigated - setting `minReplicas: 1` would remove it but also removes the
  scale-to-zero cost benefit that was the point of this switch.
- [The FQDN-placeholder substitution step in `deploy.yml` is a single point of failure: if it's
  ever skipped or the token doesn't match, the frontend silently ships with the literal
  `__API_BASE_URL__` string as its API origin] → Mitigation: the placeholder is deliberately
  distinctive (not a plausible real value), so a misconfigured deploy fails loudly and obviously
  (every API call 404s against a URL containing the placeholder) rather than silently
  misbehaving. Not worth a build-time assertion step for a POC-scale pipeline.
- [Static Web App's free tier has no SLA and a request/bandwidth cap] → Acceptable for a POC with
  presumably low traffic; documented in the cost section as a known constraint, not a blocker.
- [`az containerapp update --set-env-vars` after the Bicep deployment means CORS is briefly unset
  between "Container App created" and "env var applied"] → Only matters if a user hits the
  frontend in that exact window during the very first deploy; subsequent deploys re-apply the
  same value, so steady-state is correct. Documented, not mitigated further - disproportionate to
  fix for a POC.
- [No custom domain means no silent session refresh] → Already accepted by the user; documented in
  the guide per the spec's scenario, not re-litigated here.

## Migration Plan

No data migration. Rollout is the deploy guide itself:
1. One-time setup (account, resource group, OIDC app registration + both role assignments, repo
   variables/secrets) - per updated `infra/README.md`.
2. Push to `main` (or `workflow_dispatch` against `dev`) to run the now-fixed `deploy.yml`.
3. Verify per the guide's verification section.

Rollback: deleting the resource group (`az group delete`) removes every resource cleanly, since
nothing in this change introduces state outside it. No in-place rollback is defined for a bad
deploy beyond re-running the pipeline against a previous commit - adequate for a POC's first
deploy.
