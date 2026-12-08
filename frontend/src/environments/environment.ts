export const environment = {
  production: true,
  // Same-origin in production (Angular is served separately from the API; the API base URL is
  // provided at runtime via assets/env.json so one build works across environments).
  apiBaseUrl: '',
  devTenantHeader: null as string | null,
};
