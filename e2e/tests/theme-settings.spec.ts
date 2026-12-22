import { test, expect } from '../fixtures/test-fixtures';
import { HomePage } from '../pages/home-page';

test.describe('theme settings access', () => {
  // The seeded-tenant + registered-user flow only ever yields a Member (see AuthService.RegisterAsync)
  // — there is no product-level way yet to grant Admin (see design.md), so every e2e-created user
  // exercises the non-Admin path.

  test('a non-Admin user does not see a link to the theme-settings page', async ({
    authenticatedPage,
  }) => {
    const homePage = new HomePage(authenticatedPage);
    await expect(homePage.heading).toBeVisible();

    await expect(homePage.themeSettingsLink).toHaveCount(0);
  });

  test('a non-Admin user navigating directly to /theme-settings is redirected away', async ({
    authenticatedPage,
  }) => {
    // Wait for the fixture's own navigation (and the silent-refresh app initializer it triggers)
    // to fully settle before navigating again — otherwise this second full navigation can cancel
    // the first page's in-flight refresh request, leaving a stale refresh-token cookie that then
    // trips the backend's reuse-detection and logs the session out instead of exercising the
    // guard this test is actually about.
    await expect(new HomePage(authenticatedPage).heading).toBeVisible();

    await authenticatedPage.goto('/theme-settings');

    await expect(authenticatedPage).toHaveURL(/\/$/);
  });
});
