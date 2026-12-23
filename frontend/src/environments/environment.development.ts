export const environment = {
  production: false,
  // ng serve's proxy.conf.json forwards /api to the local API — see proxy.conf.json.
  apiBaseUrl: '',
  // Matches the backend's TenantResolutionMiddleware dev fallback (X-Tenant-Id header), since
  // real subdomains don't exist against localhost. Change this to the slug of whatever tenant
  // you seeded locally.
  devTenantHeader: 'swagger-check' as string | null,
};
