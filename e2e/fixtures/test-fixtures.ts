import { Page, test as base } from '@playwright/test';
import { createTenant, loginViaApi, registerUser, Tenant } from '../utils/api-client';

interface Credentials {
  email: string;
  password: string;
}

interface Fixtures {
  /** A freshly seeded tenant, created through the API (see utils/api-client.ts). */
  tenant: Tenant;
  /** A user registered in `tenant`, through the API. */
  credentials: Credentials;
  /**
   * A page that's already authenticated as `credentials` in `tenant` — logged in through the
   * BrowserContext's own request API (not by driving the login form), so the app's
   * silent-refresh-on-bootstrap picks the session up on first navigation. Use this for any test
   * whose actual subject is NOT the login flow itself.
   */
  authenticatedPage: Page;
}

export const test = base.extend<Fixtures>({
  // Menu enabled by default: with Menu now the app's default/fallback landing page (see
  // openspec/changes/add-menu-frontend), a tenant without it has nowhere meaningful to land post-
  // login, which every other test in this suite relies on implicitly via authenticatedPage.
  tenant: async ({ request }, use) => {
    const tenant = await createTenant(request, { enabledModules: ['Menu'] });
    await use(tenant);
  },

  credentials: async ({ request, tenant }, use) => {
    const email = `user-${Date.now()}-${Math.random().toString(36).slice(2, 6)}@example.com`;
    const password = 'Password123!';
    await registerUser(request, tenant.slug, email, password);
    await use({ email, password });
  },

  authenticatedPage: async ({ page, context, tenant, credentials }, use) => {
    await loginViaApi(context.request, tenant.slug, credentials.email, credentials.password);

    // Matches the backend's local-dev tenant-resolution header, same as the Angular interceptor's
    // environment.devTenantHeader does for app-driven requests — needed here too since this page
    // bypasses the login form and its tenant-aware requests.
    await context.setExtraHTTPHeaders({ 'X-Tenant-Id': tenant.slug });

    await page.goto('/');
    await use(page);
  },
});

export { expect } from '@playwright/test';
