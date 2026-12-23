import { Locator, Page } from '@playwright/test';

export class MenuPage {
  readonly allCategoriesButton: Locator;

  constructor(private readonly page: Page) {
    this.allCategoriesButton = page.getByTestId('menu-category-all');
  }

  async goto(): Promise<void> {
    await this.page.goto('/menu');
  }

  categoryButton(categoryId: string): Locator {
    return this.page.getByTestId(`menu-category-${categoryId}`);
  }

  dishCard(dishId: string): Locator {
    return this.page.getByTestId(`menu-dish-${dishId}`);
  }
}
