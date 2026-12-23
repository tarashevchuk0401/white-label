import { test, expect } from '../fixtures/test-fixtures';
import { Toolbar } from '../pages/toolbar';
import { loginViaApi, promoteToAdmin } from '../utils/api-client';

test.describe('admin configuration page', () => {
  // promoteToAdmin must run before login, since the role is baked into the access token issued at
  // login time — the shared `authenticatedPage` fixture logs in too early for that, so this test
  // drives login itself instead of using it.
  async function loginAsAdmin(
    page: import('@playwright/test').Page,
    context: import('@playwright/test').BrowserContext,
    tenant: { slug: string },
    credentials: { email: string; password: string },
  ): Promise<void> {
    promoteToAdmin(credentials.email);
    await loginViaApi(context.request, tenant.slug, credentials.email, credentials.password);
    await context.setExtraHTTPHeaders({ 'X-Tenant-Id': tenant.slug });
    await page.goto('/configuration');
  }

  test('admin sees a Configuration link, and the page shows only enabled-module tabs', async ({
    page,
    context,
    tenant,
    credentials,
  }) => {
    await loginAsAdmin(page, context, tenant, credentials);

    const toolbar = new Toolbar(page);
    await expect(toolbar.configurationLink).toBeVisible();

    await expect(page.getByRole('tab', { name: 'Theme' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'Menu' })).toBeVisible();
    await expect(page.getByRole('tab', { name: 'About us' })).toHaveCount(0);
    await expect(page.getByRole('tab', { name: 'Info' })).toHaveCount(0);
  });

  test('admin can create, edit, and delete a category and a dish, with a cascade-delete warning', async ({
    page,
    context,
    tenant,
    credentials,
  }) => {
    await loginAsAdmin(page, context, tenant, credentials);

    await page.getByRole('tab', { name: 'Menu' }).click();

    // Create a category.
    await page.getByTestId('category-add-button').click();
    await page.getByTestId('category-dialog-name').fill('Desserts');
    await page.getByTestId('category-dialog-submit').click();
    const categoryRow = page.locator('tr[data-testid^="category-row-"]', { hasText: 'Desserts' });
    await expect(categoryRow).toBeVisible();
    const categoryId = (await categoryRow.getAttribute('data-testid'))!.replace('category-row-', '');

    // Switch to Dishes and create a dish under it.
    await page.getByTestId('menu-admin-section-dishes').click();
    await page.getByTestId('dish-add-button').click();
    await page.getByTestId('dish-dialog-category').click();
    await page.getByRole('option', { name: 'Desserts' }).click();
    await page.getByTestId('dish-dialog-name').fill('Cheesecake');
    await page.getByTestId('dish-dialog-price').fill('70');
    await page.getByTestId('dish-dialog-weight').fill('120');
    await page.getByTestId('dish-dialog-submit').click();
    const dishRow = page.locator('tr[data-testid^="dish-row-"]', { hasText: 'Cheesecake' });
    await expect(dishRow).toBeVisible();
    await expect(dishRow).toContainText('Desserts');

    // Edit the dish. Wait for the dialog's form to actually hydrate with the existing dish's
    // values before typing — filling immediately after the dialog opens can race Angular's own
    // initial render, which then overwrites the just-typed value with the pre-fill.
    const dishId = (await dishRow.getAttribute('data-testid'))!.replace('dish-row-', '');
    await page.getByTestId(`dish-edit-${dishId}`).click();
    await expect(page.getByTestId('dish-dialog-name')).toHaveValue('Cheesecake');
    await page.getByTestId('dish-dialog-name').fill('Cheesecake Deluxe');
    await page.getByTestId('dish-dialog-submit').click();
    await expect(page.locator('tr[data-testid^="dish-row-"]', { hasText: 'Cheesecake Deluxe' })).toBeVisible();

    // Delete the category — expect the cascade-delete warning naming the one dish.
    await page.getByTestId('menu-admin-section-categories').click();
    await page.getByTestId(`category-delete-${categoryId}`).click();
    await expect(page.getByText(/This will also delete 1 dish/)).toBeVisible();
    await page.getByTestId('confirm-dialog-confirm').click();

    await expect(page.getByTestId(`category-row-${categoryId}`)).toHaveCount(0);
    await page.getByTestId('menu-admin-section-dishes').click();
    await expect(page.getByTestId(`dish-row-${dishId}`)).toHaveCount(0);
  });
});
