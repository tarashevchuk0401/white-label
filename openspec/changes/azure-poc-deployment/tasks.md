# Tasks

## 1. Replace App Service with Container Apps in Bicep

- [x] 1.1 Add `logAnalyticsCustomerId` and `logAnalyticsSharedKey` outputs to
      `infra/modules/observability.bicep` (the latter via `listKeys().primarySharedKey`, marked
      `@secure()` wherever it's consumed). Verify with `az bicep build --file
      infra/modules/observability.bicep` succeeding and the new outputs appearing in its compiled
      JSON.
- [x] 1.2 Add a `Microsoft.App/managedEnvironments` resource to a new
      `infra/modules/containerAppsEnvironment.bicep`, named `${namePrefix}-env`, wired to the Log
      Analytics outputs from 1.1. Verify with `az bicep build` succeeding on the new module in
      isolation.
- [x] 1.3 Add a new `infra/modules/containerApp.bicep` replacing `appService.bicep`: a
      `Microsoft.App/containerApps` resource (`${namePrefix}-api`) with `SystemAssigned` identity,
      external ingress on target port `8080`, `scale.minReplicas: 0` / `maxReplicas: 1`, ACR pull
      via that identity (same `AcrPull` role assignment pattern `appService.bicep` used), and
      secrets sourced from Key Vault via `secrets[].keyVaultUrl` + `identity: 'system'`,
      referenced by `env[].secretRef` for `ConnectionStrings__Default` and `Jwt__Secret`, plus
      plain `env` entries for `ASPNETCORE_ENVIRONMENT`, `Cors__AllowedOrigins__0` (placeholder
      value, set for real post-deploy per task 2.3), and `APPLICATIONINSIGHTS_CONNECTION_STRING`.
      Also grant this container app's identity **Key Vault Secrets User** on the vault, in Bicep.
      Verify with `az bicep build` succeeding and a manual read-through confirming every app
      setting `appService.bicep` passed has an equivalent here.
- [x] 1.4 Delete `infra/modules/appServicePlan.bicep` and `appService.bicep`. Update
      `infra/main.bicep`: remove the `appServicePlanSku` parameter and the `appServicePlan`/
      `appService` module blocks, add `containerAppsEnvironment`/`containerApp` module blocks
      wired the same way (containerRegistry, keyVault, postgres connection string, observability),
      and rename the `apiHostname`/`apiAppName` outputs to reflect the Container App (e.g.
      `apiHostname` → the container app's `properties.configuration.ingress.fqdn`, `apiAppName` →
      the container app's name). Verify with `az deployment group validate` against
      `main.parameters.dev.json` (no real resource group needed - `validate` only checks the
      template compiles and parameters resolve).

## 2. Retarget `deploy.yml` for Container Apps

- [x] 2.1 In the "Deploy infrastructure" step, update the `jq -r` output lines to match the
      renamed Bicep outputs from 1.4 (`api_hostname` from `apiHostname`, `api_app_name` from
      `apiAppName`), alongside the existing `static_web_app_hostname`. Verify by inspecting the
      step's `$GITHUB_OUTPUT` writes line by line against `main.bicep`'s actual output names.
- [x] 2.2 Replace the "Update App Service container tag" step with `az containerapp update --name
      "${{ steps.infra.outputs.api_app_name }}" --resource-group "$RESOURCE_GROUP" --image
      "${{ steps.infra.outputs.acr_login_server }}/whitelabel-api:${{ github.sha }}"`. Verify by
      confirming the step references the renamed outputs from 2.1 and matches the Container Apps
      CLI syntax (not the App Service one it replaces).
- [x] 2.3 Replace the CORS step added earlier (`az webapp config appsettings set`) with `az
      containerapp update --name "${{ steps.infra.outputs.api_app_name }}" --resource-group
      "$RESOURCE_GROUP" --set-env-vars Cors__AllowedOrigins__0=https://${{
      steps.infra.outputs.static_web_app_hostname }}`. Verify the same way: confirm it runs right
      after "Deploy infrastructure" and uses the Container Apps CLI syntax.
- [x] 2.4 Add a step right before "Build frontend" that substitutes the real API hostname into the
      frontend's placeholder: `sed -i "s|__API_BASE_URL__|https://${{
      steps.infra.outputs.api_hostname }}|" frontend/src/environments/environment.ts`. Verify by
      confirming the step runs after `steps.infra` is populated and before `npm run build`, and
      that the placeholder string matches exactly what task 3.1 ships in the frontend.

## 3. Revert the frontend's API base URL to a CI-resolved placeholder

- [x] 3.1 Update `frontend/src/environments/environment.ts`: set `apiBaseUrl` back to a literal
      placeholder token, `'__API_BASE_URL__'`, with a comment explaining `deploy.yml` substitutes
      the real Container App hostname at build time (per task 2.4) because that hostname isn't
      knowable until the Container Apps Environment exists. Verify with `npm run build --
      --configuration production` in `frontend/` succeeding (the placeholder is a valid string, so
      the build itself isn't expected to fail) and `grep -o '__API_BASE_URL__'
      dist/frontend/browser/main-*.js` confirming the placeholder - not a real hostname - is what
      ships when the substitution step hasn't run.
- [x] 3.2 Confirm `frontend/src/environments/environment.development.ts` is still untouched
      (unaffected by this revision; it never held a real hostname to begin with).

## 4. Fix the Key Vault role assignment wording in the one-time setup docs

- [x] 4.1 Re-read the `Key Vault Secrets User` step already added to `infra/README.md`'s one-time
      setup and remove the reference to `appService.bicep` by name (that file no longer exists);
      rephrase to say the running API's own identity gets the equivalent grant directly in Bicep
      (per task 1.3), so this manual step is specifically about the CI identity. Verify by
      re-reading the section and confirming it names no file that was deleted in task 1.4.

## 5. Update the deployment guide for Container Apps

- [x] 5.1 Update the cost table in `docs/deployment/azure-poc-guide.md`: replace the "App Service
      Plan (API) — B1 — ~$13" row with "Container Apps (API) — Consumption, `minReplicas: 0` —
      likely $0, covered by the free monthly grant (180k vCPU-seconds, 360k GiB-seconds, 2M
      requests) at POC traffic" and update the estimated total accordingly. Verify by confirming
      the table lists Container Apps, not App Service, and the total reflects the new estimate.
- [x] 5.2 Update the "Verify your deployment" section's API-reachability check: it currently
      assumes a static `wl-dev-api.azurewebsites.net` URL. Replace with instructions to look up the
      live hostname (from the GitHub Actions "Deploy infrastructure" step's output, or `az
      containerapp show --name wl-dev-api --resource-group rg-whitelabel-dev --query
      properties.configuration.ingress.fqdn -o tsv`) before curling it. Verify by confirming no
      step in the guide assumes a fixed, predictable API hostname.
- [x] 5.3 Add the cold-start-after-idle limitation (alongside the existing session-refresh one) to
      the guide's limitations section: the first request after an idle period will be noticeably
      slower. Verify by confirming the guide states this before the verification section, so a
      user doesn't mistake a cold start for a broken deploy.
- [x] 5.4 Update the "Troubleshooting" section's resource-name-collision entry to apply only to
      the Static Web App hostname (`wl-<env>-web`), not the API - the Container App's public
      hostname gets a random suffix specifically to avoid this failure mode. Verify by confirming
      the entry no longer implies the API's name needs to be globally unique.

## 6. End-to-end dry run

- [x] 6.1 Run `az deployment group what-if` against `infra/main.bicep` with
      `main.parameters.dev.json` (using a throwaway resource group) to confirm the template still
      deploys cleanly with the documented parameters, before relying on the live pipeline. Verify
      by confirming the `what-if` output shows only expected creates, no unexpected deletes or
      replacements.
- [ ] 6.2 Following the written guide exactly (fresh eyes, or a clean checklist pass), run the
      full one-time setup + trigger the pipeline + complete the verification section end to end.
      Verify by confirming every scenario in `specs/azure-poc-deployment/spec.md` passes as
      written: CORS allows the deployed frontend's origin, the frontend calls the real API origin
      (not the placeholder), the CI identity can read the migration connection string, the
      register/login round trip succeeds, and the cold-start-after-idle behavior matches what the
      guide describes.

## Workflow follow-up

- Archive this change once the live dry run in 6.2 has been completed successfully at least once
  against a real (non-throwaway) `dev` environment.
- Verify the archived result reflects the actual deployed state (e.g. update the guide if the
  live run surfaced any step that needed adjustment).
