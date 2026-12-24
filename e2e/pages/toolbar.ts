import { Locator, Page } from '@playwright/test';

/** The persistent app shell's toolbar — present on every route, see shell/app-toolbar. */
export class Toolbar {
  readonly logo: Locator;
  readonly tenantName: Locator;
  readonly menuNavButton: Locator;
  readonly aboutUsNavButton: Locator;
  readonly contactNavButton: Locator;
  readonly infoNavButton: Locator;
  readonly accountMenuTrigger: Locator;
  readonly loginLink: Locator;
  readonly registerLink: Locator;
  readonly profileLink: Locator;
  readonly cartLink: Locator;
  readonly logoutButton: Locator;
  readonly configurationLink: Locator;
  readonly menuToggle: Locator;
  readonly drawer: Locator;

  constructor(private readonly page: Page) {
    this.logo = page.getByTestId('toolbar-logo');
    this.tenantName = page.getByTestId('toolbar-tenant-name');
    this.menuNavButton = page.getByTestId('toolbar-nav-Menu');
    this.aboutUsNavButton = page.getByTestId('toolbar-nav-About us');
    this.contactNavButton = page.getByTestId('toolbar-nav-Contact');
    this.infoNavButton = page.getByTestId('toolbar-nav-Info');
    this.accountMenuTrigger = page.getByTestId('toolbar-account-menu-trigger');
    // Login/Register/Profile/Cart/Logout now live inside the account menu — see
    // shell/app-toolbar's `#accountMenu`. Call openAccountMenu() before asserting on or
    // interacting with any of these.
    this.loginLink = page.getByTestId('toolbar-login-link');
    this.registerLink = page.getByTestId('toolbar-register-link');
    this.profileLink = page.getByTestId('toolbar-profile-link');
    this.cartLink = page.getByTestId('toolbar-cart-link');
    this.logoutButton = page.getByTestId('logout-button');
    this.configurationLink = page.getByTestId('configuration-link');
    this.menuToggle = page.getByTestId('toolbar-menu-toggle');
    this.drawer = page.getByTestId('toolbar-drawer');
  }

  /** Opens the account menu so its items become visible and interactable. */
  async openAccountMenu(): Promise<void> {
    await this.accountMenuTrigger.click();
  }
}
