import { test, expect } from '../fixtures/test-fixtures';
import { Toolbar } from '../pages/toolbar';

test.describe('profile', () => {
  test('a signed-in user can view and update their User Info, and see their order history and cart', async ({
    authenticatedPage,
    credentials,
  }) => {
    const toolbar = new Toolbar(authenticatedPage);
    await toolbar.openAccountMenu();
    await toolbar.profileLink.click();

    await expect(authenticatedPage).toHaveURL(/\/profile$/);
    await expect(authenticatedPage.getByRole('tab', { name: 'User Info' })).toBeVisible();
    await expect(authenticatedPage.getByRole('tab', { name: 'History of orders' })).toBeVisible();

    // Email shows the registered address and cannot be edited.
    const emailInput = authenticatedPage.getByTestId('user-info-email');
    await expect(emailInput).toHaveValue(credentials.email);
    await expect(emailInput).toBeDisabled();

    // Fill and save the editable fields.
    await authenticatedPage.getByTestId('user-info-first-name').fill('Jane');
    await authenticatedPage.getByTestId('user-info-last-name').fill('Doe');
    await authenticatedPage.getByTestId('user-info-phone-number').fill('555-1234');
    await authenticatedPage.getByTestId('user-info-save').click();

    await expect(authenticatedPage.getByText('Profile saved successfully')).toBeVisible();

    // Reload and confirm the saved values are still shown.
    await authenticatedPage.reload();
    await expect(authenticatedPage.getByTestId('user-info-first-name')).toHaveValue('Jane');
    await expect(authenticatedPage.getByTestId('user-info-last-name')).toHaveValue('Doe');
    await expect(authenticatedPage.getByTestId('user-info-phone-number')).toHaveValue('555-1234');

    // History of orders now shows real (empty, for this fresh user) order history — see
    // add-cart-and-orders.
    await authenticatedPage.getByRole('tab', { name: 'History of orders' }).click();
    await expect(authenticatedPage.getByTestId('order-history-empty')).toBeVisible();

    // Cart, reached from the account menu, now shows the real (empty) cart.
    await toolbar.openAccountMenu();
    await toolbar.cartLink.click();
    await expect(authenticatedPage).toHaveURL(/\/cart$/);
    await expect(authenticatedPage.getByTestId('cart-empty-message')).toBeVisible();
  });

  test('a signed-out visitor navigating directly to /profile is sent to the login page', async ({
    page,
    context,
    tenant,
  }) => {
    await context.setExtraHTTPHeaders({ 'X-Tenant-Id': tenant.slug });

    await page.goto('/profile');

    await expect(page).toHaveURL(/\/login$/);
  });
});
