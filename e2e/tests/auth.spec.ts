import { test, expect } from '../fixtures/test-fixtures';
import { LoginPage } from '../pages/login-page';
import { HomePage } from '../pages/home-page';

test.describe('authentication', () => {
  test('a registered user can log in through the UI and reach the home page', async ({
    page,
    tenant,
    credentials,
    context,
  }) => {
    // Matches the backend's local-dev tenant-resolution header (see TenantResolutionMiddleware)
    // so this page resolves to `tenant` instead of whatever default the dev environment has.
    await context.setExtraHTTPHeaders({ 'X-Tenant-Id': tenant.slug });

    const loginPage = new LoginPage(page);
    await loginPage.goto();
    await loginPage.login(credentials.email, credentials.password);

    const homePage = new HomePage(page);
    await expect(homePage.heading).toBeVisible();
    await expect(homePage.heading).toContainText(tenant.slug);
  });

  test('an already-authenticated session survives a page reload', async ({
    authenticatedPage,
  }) => {
    const homePage = new HomePage(authenticatedPage);
    await expect(homePage.heading).toBeVisible();

    await authenticatedPage.reload();

    // Exercises the silent-refresh-on-bootstrap behavior (auth-session-init.ts): without it, a
    // reload would drop back to the login page even though the refresh-token cookie is still valid.
    await expect(homePage.heading).toBeVisible();
  });

  test('logging out returns to the login page and blocks the home route', async ({
    authenticatedPage,
  }) => {
    const homePage = new HomePage(authenticatedPage);
    await homePage.logoutButton.click();

    await expect(authenticatedPage).toHaveURL(/\/login$/);

    await authenticatedPage.goto('/');
    await expect(authenticatedPage).toHaveURL(/\/login$/);
  });
});
