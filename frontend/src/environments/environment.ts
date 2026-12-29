export const environment = {
  production: true,
  // The frontend (Static Web App) and API (Container App) are on different Azure hostnames, so a
  // relative/same-origin apiBaseUrl would 404. The Container App's public hostname isn't known
  // until its environment is created, so it can't be a literal value here — deploy.yml substitutes
  // this placeholder with the real hostname right before the production build runs. See
  // openspec/changes/azure-poc-deployment.
  apiBaseUrl: '__API_BASE_URL__',
  devTenantHeader: null as string | null,
};
