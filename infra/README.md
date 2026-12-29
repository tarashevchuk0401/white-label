# Infrastructure

Bicep templates for the Azure resources this app needs: an Azure Container App (Consumption plan,
scale-to-zero) for the API, Azure Static Web Apps for the Angular build, Azure Database for
PostgreSQL Flexible Server, an Azure Container Registry, Key Vault, and Log Analytics +
Application Insights.

## One-time setup (per environment: dev, staging, prod)

These steps are not automated by this repo — run them once per environment before the first
deploy.

1. **Create the resource group** (kept outside Bicep to avoid subscription-scope deployments):

   ```bash
   az group create --name rg-whitelabel-dev --location eastus
   ```

2. **Create an Azure AD App Registration with a federated credential**, so GitHub Actions can
   authenticate via OIDC — no client secret is ever stored:

   ```bash
   az ad app create --display-name "white-label-github-actions"
   # note the appId (client ID) from the output, then:
   az ad sp create --id <appId>
   az role assignment create --assignee <appId> --role Contributor \
     --scope /subscriptions/<subscriptionId>/resourceGroups/rg-whitelabel-dev
   ```

   `Contributor` is a management-plane role — it lets the pipeline create/update resources, but
   the Key Vault in this template has `enableRbacAuthorization: true`, so *reading a secret's
   value* (what `deploy.yml`'s migrations step does) is a separate data-plane action that
   `Contributor` does not grant. Also assign `Key Vault Secrets User` at the same resource-group
   scope — it applies once the vault is created by the first deploy, so it doesn't need to wait
   for the vault to exist:

   ```bash
   az role assignment create --assignee <appId> --role "Key Vault Secrets User" \
     --scope /subscriptions/<subscriptionId>/resourceGroups/rg-whitelabel-dev
   ```

   `containerApp.bicep` also creates role assignments of its own (granting the Container App's
   *own* managed identity `AcrPull` and `Key Vault Secrets User`) — and creating a role assignment
   is itself a privileged action that `Contributor` deliberately excludes
   (`Microsoft.Authorization/*/Write` is explicitly in `Contributor`'s `notActions`, by design, so
   a Contributor-only identity can't escalate its own access). Without this, the deploy fails with
   `Authorization failed ... does not have permission to perform action
   'Microsoft.Authorization/roleAssignments/write'`. Grant **`User Access Administrator`** at the
   same resource-group scope — meaningfully more powerful than the roles above (it lets the holder
   manage IAM role assignments within that scope), so treat it as a deliberate choice, not a
   reflexive one:

   ```bash
   az role assignment create --assignee <appId> --role "User Access Administrator" \
     --scope /subscriptions/<subscriptionId>/resourceGroups/rg-whitelabel-dev
   ```

   ```bash
   az ad app federated-credential create --id <appId> --parameters '{
     "name": "github-dev-environment",
     "issuer": "https://token.actions.githubusercontent.com",
     "subject": "repo:<org>/white-label:environment:dev",
     "audiences": ["api://AzureADTokenExchange"]
   }'
   ```

   Two things make the subject easy to get wrong, and a failed run is the fastest way to get it
   right:
   - It must be `environment:<name>`, not `ref:refs/heads/<branch>` — `deploy.yml`'s `deploy` job
     declares `environment:` unconditionally (even for a plain push to `main`, where it resolves to
     `dev`), and GitHub mints the OIDC token's subject as `repo:<org>/<repo>:environment:<name>`
     whenever a job declares `environment:`, regardless of what triggered the run.
   - Depending on your GitHub org/repo settings, the subject may also embed **immutable owner/repo
     IDs**: `repo:<org>@<ownerId>/white-label@<repoId>:environment:<name>` instead of the plain
     `repo:<org>/white-label:environment:<name>` form above. There's no reliable way to predict
     which form your repo uses in advance.

   The robust way to get this exactly right: deploy once, expect the first run to fail at
   `azure/login@v2` with `AADSTS700213: No matching federated identity record found for presented
   assertion subject '...'`, copy the **exact** subject string from that error, and create (or
   update) the federated credential with it verbatim. Then re-run the failed job — no new commit
   needed, since this is purely an Azure AD-side fix. Repeat the whole federated-credential step
   (including this first-failure-then-fix cycle) with `environment:staging` / `environment:prod`
   before deploying those environments.

3. **Add repo variables** (Settings → Secrets and variables → Actions → Variables) — these are not
   secret once OIDC is set up: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`.

4. **Add repo secrets**: `POSTGRES_ADMIN_PASSWORD`, `JWT_SECRET` (32+ random characters) — per
   environment if they differ.

## Deploying

`deploy.yml` runs `az deployment group create` against `main.bicep` with the matching
`main.parameters.<env>.json` file. To do the same manually:

```bash
az deployment group what-if \
  --resource-group rg-whitelabel-dev \
  --template-file main.bicep \
  --parameters main.parameters.dev.json \
  --parameters postgresAdminPassword=<...> jwtSecret=<...>
```

Drop `what-if` for a real deployment.

## Known production hardening gaps (deliberately out of scope for this starter)

- **Postgres firewall**: defaults to allowing all Azure service IPs (`0.0.0.0`–`0.0.0.0`, Azure's
  shorthand for "any Azure-hosted IP"), since a Consumption-plan Container App doesn't get a
  static outbound IP without VNet integration. Move to VNet integration + a private endpoint
  before handling real tenant data.
- **Refresh-token cookie `SameSite=Strict`**: this only survives being sent between the API and
  the Static Web App if both end up under the **same parent domain** via custom domains (e.g.
  `api.yourapp.com` and `app.yourapp.com` — cookie "site" scoping is based on the registrable
  domain, not the full origin, so subdomains of one domain count as the same site). Without custom
  domains, the API's `*.azurecontainerapps.io` and the SWA's `*.azurestaticapps.net` are different
  sites, and the cookie will not be sent between them — refresh will silently fail. Either
  configure custom domains sharing a parent domain, or relax the cookie to `SameSite=None` (still
  `Secure`) and rely on other CSRF defenses if that's not possible for your deployment.
