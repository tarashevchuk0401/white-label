import { test, expect } from '../fixtures/test-fixtures';
import { LoginPage } from '../pages/login-page';
import { Toolbar } from '../pages/toolbar';

test.describe('authentication', () => {
  test('a registered user can log in through the UI and reach the menu page', async ({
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

    await expect(page).toHaveURL(/\/menu$/);
    const toolbar = new Toolbar(page);
    await toolbar.openAccountMenu();
    await expect(toolbar.logoutButton).toBeVisible();
  });

  test('an already-authenticated session survives a page reload', async ({ authenticatedPage }) => {
    const toolbar = new Toolbar(authenticatedPage);
    await toolbar.openAccountMenu();
    await expect(toolbar.logoutButton).toBeVisible();

    await authenticatedPage.reload();

    // Exercises the silent-refresh-on-bootstrap behavior (auth-session-init.ts): without it, a
    // reload would drop back to showing Login/Register even though the refresh-token cookie is
    // still valid.
    await toolbar.openAccountMenu();
    await expect(toolbar.logoutButton).toBeVisible();
  });

  test('logging out navigates to the login page; the menu page stays reachable afterward', async ({
    authenticatedPage,
  }) => {
    const toolbar = new Toolbar(authenticatedPage);
    await toolbar.openAccountMenu();
    await toolbar.logoutButton.click();

    await expect(authenticatedPage).toHaveURL(/\/login$/);

    // Unlike the old authGuard-protected home route, '/' is now public (it's just the menu page) —
    // logging out does not block it.
    await authenticatedPage.goto('/');
    await expect(authenticatedPage).toHaveURL(/\/menu$/);
    await toolbar.openAccountMenu();
    await expect(toolbar.loginLink).toBeVisible();
    await expect(toolbar.logoutButton).toHaveCount(0);
  });
});
