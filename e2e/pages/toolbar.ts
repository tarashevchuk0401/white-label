import { Locator, Page } from '@playwright/test';

/** The persistent app shell's toolbar — present on every route, see shell/app-toolbar. */
export class Toolbar {
  readonly logo: Locator;
  readonly tenantName: Locator;
  readonly menuNavButton: Locator;
  readonly aboutUsNavButton: Locator;
  readonly contactNavButton: Locator;
  readonly infoNavButton: Locator;
  readonly loginLink: Locator;
  readonly registerLink: Locator;
  readonly logoutButton: Locator;
  readonly themeSettingsLink: Locator;
  readonly menuToggle: Locator;
  readonly drawer: Locator;

  constructor(private readonly page: Page) {
    this.logo = page.getByTestId('toolbar-logo');
    this.tenantName = page.getByTestId('toolbar-tenant-name');
    this.menuNavButton = page.getByTestId('toolbar-nav-Menu');
    this.aboutUsNavButton = page.getByTestId('toolbar-nav-About us');
    this.contactNavButton = page.getByTestId('toolbar-nav-Contact');
    this.infoNavButton = page.getByTestId('toolbar-nav-Info');
    this.loginLink = page.getByTestId('toolbar-login-link');
    this.registerLink = page.getByTestId('toolbar-register-link');
    this.logoutButton = page.getByTestId('logout-button');
    this.themeSettingsLink = page.getByTestId('theme-settings-link');
    this.menuToggle = page.getByTestId('toolbar-menu-toggle');
    this.drawer = page.getByTestId('toolbar-drawer');
  }
}
