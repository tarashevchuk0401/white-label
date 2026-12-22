import { Locator, Page } from '@playwright/test';

export class HomePage {
  readonly heading: Locator;
  readonly logoutButton: Locator;
  readonly themeSettingsLink: Locator;

  constructor(private readonly page: Page) {
    this.heading = page.getByTestId('home-heading');
    this.logoutButton = page.getByTestId('logout-button');
    this.themeSettingsLink = page.getByTestId('theme-settings-link');
  }
}
