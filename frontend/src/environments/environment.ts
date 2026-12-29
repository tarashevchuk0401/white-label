export const environment = {
  production: true,
  // The frontend (Static Web App) and API (Container App) are on different Azure hostnames, so a
  // relative/same-origin apiBaseUrl would 404. The Container App's public hostname isn't known
  // until its environment is created, so it can't be a literal value here — deploy.yml substitutes
  // this placeholder with the real hostname right before the production build runs. See
  // openspec/changes/azure-poc-deployment.
  apiBaseUrl: '__API_BASE_URL__',
  // Normally null in production — there's no custom domain here, so subdomain-based tenant
  // resolution can't work, and the dev environment's API runs ASPNETCORE_ENVIRONMENT=Development
  // specifically to accept this header as a fallback (see infra/main.bicep's aspNetCoreEnvironment
  // param). Must match a real tenant's slug. Revert to null once a custom domain makes subdomain
  // resolution possible.
  devTenantHeader: 'swagger-check' as string | null,
};
