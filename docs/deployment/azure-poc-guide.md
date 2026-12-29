# Deploying to Azure (proof-of-concept)

This walks through getting the app live on Azure for the first time, as cheaply as possible. It
assumes no existing Azure subscription and no custom domain. It is **not** a production
deployment guide — see the limitations called out below and in `infra/README.md`'s "Known
production hardening gaps".

## 1. Create an Azure account

If you don't already have one:

1. Go to the Azure free account sign-up and create an account with starting credit (currently a
   time-limited credit plus a set of always-free service tiers — check the current offer when you
   sign up, since the credit amount and duration change over time).
2. Once signed in, confirm you have an active subscription: `az login` (installs the Azure CLI
   first if you don't have it), then `az account show`.
3. Note your subscription ID from that output — you'll need it below.

## 2. What this deploys, and what it costs

This repo's `infra/main.bicep` provisions the following, all at the cheapest SKU that still works
for a real (if low-traffic) deployment:

| Resource | SKU | Est. monthly cost |
|---|---|---|
| Container App (API) | Consumption, `minReplicas: 0` | likely $0 — covered by the free monthly grant (180k vCPU-seconds, 360k GiB-seconds, 2M requests) at POC traffic |
| Postgres Flexible Server | Burstable B1ms, 32GB | ~$12–15 |
| Static Web App (frontend) | Free | $0 |
| Container Registry | Basic | ~$5 |
| Key Vault | pay-per-operation | well under $1 for this traffic |
| Log Analytics + Application Insights | pay-as-you-go ingestion | a few dollars at most for POC traffic |

**Estimated total: roughly $18–22/month** while the resources exist — almost entirely Postgres and
the Container Registry, since the API's compute is expected to stay within its free grant at this
traffic level. Postgres Burstable B1ms is already the cheapest managed-Postgres option on Azure;
there's no free tier for it. You stop paying for everything except a few cents of Key
Vault/Log Analytics retention the moment you delete the resource group (`az group delete --name
rg-whitelabel-dev`).

**Alternatives considered and rejected for this POC:**
- *Azure App Service*, including its Free (F1) tier — not viable at all: Free/Shared App Service
  tiers are Windows-only and don't support Linux containers, which is how this API is packaged.
  B1 (the cheapest tier that does support containers) was the original choice here, at ~$13/mo
  always-on, before switching to Container Apps to get closer to $0.
- *Azure Functions (Consumption)* — also scales to zero and free at this traffic, but rehosting
  this ASP.NET Core API as a Functions app is a much bigger rewrite than swapping the compute
  resource type, and out of proportion for a POC.

## 3. Known limitations of this POC deployment

- **No silent session refresh across origins.** The API (`*.azurecontainerapps.io`) and the
  frontend (`*.azurestaticapps.net`) are different sites without a custom domain, and the
  refresh-token cookie is `SameSite=Strict`. In practice: once your 15-minute access token
  expires, you'll be prompted to log in again — the app will not silently refresh your session in
  the background. This is accepted for the POC; fixing it requires a custom domain (see
  `infra/README.md`).
- **Cold starts after idle periods.** The API's Container App runs on the Consumption plan with
  `minReplicas: 0` — it's *this* that gets the deployment close to $0/month, but it means the
  container scales down to zero when idle, and the first request after any idle period (not just
  after a deploy) will be noticeably slower — potentially several seconds — while it cold-starts.
  Don't mistake this for a broken deployment; just wait for the first request to complete.
- **No autoscale beyond Consumption's own scale-to-zero/up behavior, no SLA on the free Static Web
  App tier.** Acceptable for a POC with no uptime commitment.

## 4. One-time setup

Follow `infra/README.md`'s "One-time setup" section in order: create the resource group, create
the OIDC-federated Azure AD app registration (**including both role assignments** — `Contributor`
*and* `Key Vault Secrets User`, since the Key Vault here uses RBAC authorization and the pipeline's
migration step needs to read a secret value, which `Contributor` alone does not permit), add the
repo variables (`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`), and add the repo
secrets (`POSTGRES_ADMIN_PASSWORD`, `JWT_SECRET`).

## 5. Trigger the deploy

- **Push to `main`** deploys to the `dev` environment automatically.
- Or run the `Deploy` workflow manually via **Actions → Deploy → Run workflow**, choosing
  `staging` or `prod` (not needed for this first POC deploy — use `dev`).

The workflow (`.github/workflows/deploy.yml`) runs CI, deploys the Bicep template, configures the
API's CORS setting to allow the Static Web App's real hostname, builds and pushes the API
container image, updates the Container App to use it, applies database migrations, injects the
live API hostname into the frontend build, and deploys the frontend — in that order.

## 6. Verify your deployment

Unlike an App Service, a Container App's public hostname includes a random, environment-assigned
suffix that isn't predictable ahead of time — look it up first:

```bash
az containerapp show --name wl-dev-api --resource-group rg-whitelabel-dev \
  --query properties.configuration.ingress.fqdn -o tsv
```

(or read it from the GitHub Actions run's "Deploy infrastructure" step output). Call this
`$API_HOSTNAME` below.

1. **API is up**: `curl -i https://$API_HOSTNAME/api/auth/login` (any routed path works — there's
   no Swagger UI, OpenAPI document, or health-check endpoint reachable outside `IsDevelopment()`,
   so don't expect one) should return an HTTP response (e.g. 400/401, not a connection
   timeout/502) over HTTPS — that's enough to confirm the container is actually up and the
   ASP.NET Core pipeline is routing requests. If it's the very first request in a while, expect a
   cold start (see limitation above) before it responds.
2. **Frontend loads and themes correctly**: open
   `https://<static-web-app-hostname>` (find the exact hostname in the GitHub Actions run's
   "Deploy infrastructure" step output, or `az staticwebapp show --name wl-dev-web --resource-group
   rg-whitelabel-dev --query defaultHostname -o tsv`) — the page should load and render the
   tenant's theme, not a blank page or a CORS error in the browser console.
3. **Register-then-login round trip**: use the frontend's register page to create an account,
   then log in with it. A successful login confirms the frontend reached the API (at
   `$API_HOSTNAME`, not the `__API_BASE_URL__` placeholder), CORS allowed the request, and the
   database migration ran. Remember the limitations above — after 15 minutes you'll need to log
   in again, and the first request after any idle period will be slow; neither is a bug.

## 7. Troubleshooting

- **Resource creation fails with a name-already-exists error for `wl-dev-web`**: Static Web App
  hostnames under `azurestaticapps.net` are name-derived and unique across *all* Azure customers,
  not just your subscription — `wl-dev` may already be taken by someone else. (The API's Container
  App doesn't have this problem — its public hostname gets a random, environment-assigned suffix
  specifically to avoid this.) Pick a different `environmentName` (edit
  `infra/main.parameters.dev.json`'s `environmentName` value and the matching
  `RESOURCE_GROUP`/`ENVIRONMENT_NAME` references in `deploy.yml`, or deploy under a different
  environment name entirely, e.g. `dev2`). This doesn't require touching or deleting anything
  already created under a different, successfully-claimed name.
- **Migrations step fails with a 403 reading the Key Vault secret**: the CI service principal is
  missing the `Key Vault Secrets User` role — re-check step 4 above; `Contributor` alone is not
  enough.
- **Frontend loads but API calls fail with a CORS error in the browser console**: confirm the
  "Configure API CORS for the Static Web App" step in the GitHub Actions run succeeded and ran
  *after* the Static Web App was created in the same run.
- **Frontend's API calls 404 against a URL literally containing `__API_BASE_URL__`**: the "Inject
  the live API hostname into the frontend build" step in `deploy.yml` didn't run, or ran before
  the Container App's hostname was known — check that it's positioned after "Deploy
  infrastructure" and before "Build frontend".
