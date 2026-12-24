import { test, expect } from '../fixtures/test-fixtures';
import { Toolbar } from '../pages/toolbar';

test.describe('configuration page access', () => {
  // The seeded-tenant + registered-user flow only ever yields a Member (see AuthService.RegisterAsync)
  // — there is no product-level way yet to grant Admin (see design.md), so every e2e-created user
  // exercises the non-Admin path.

  test('a non-Admin user does not see a link to the configuration page', async ({
    authenticatedPage,
  }) => {
    const toolbar = new Toolbar(authenticatedPage);
    await toolbar.openAccountMenu();
    await expect(toolbar.logoutButton).toBeVisible();

    await expect(toolbar.configurationLink).toHaveCount(0);
  });

  test('a non-Admin user navigating directly to /configuration is redirected away', async ({
    authenticatedPage,
  }) => {
    // Wait for the fixture's own navigation (and the silent-refresh app initializer it triggers)
    // to fully settle before navigating again — otherwise this second full navigation can cancel
    // the first page's in-flight refresh request, leaving a stale refresh-token cookie that then
    // trips the backend's reuse-detection and logs the session out instead of exercising the
    // guard this test is actually about.
    const toolbar = new Toolbar(authenticatedPage);
    await toolbar.openAccountMenu();
    await expect(toolbar.logoutButton).toBeVisible();

    await authenticatedPage.goto('/configuration');

    // adminGuard redirects to '/', which itself now redirects on to the menu page.
    await expect(authenticatedPage).toHaveURL(/\/menu$/);
  });
});
