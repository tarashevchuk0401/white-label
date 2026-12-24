import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Router, provideRouter } from '@angular/router';
import { BreakpointObserver } from '@angular/cdk/layout';
import { MatMenuTrigger } from '@angular/material/menu';
import { of } from 'rxjs';
import { AppToolbar } from './app-toolbar';
import { AuthService } from '../../core/auth/auth.service';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { TenantConfig } from '../../core/tenant/tenant-config.model';
import { CartService } from '../../core/cart/cart.service';
import { CartItem } from '../../core/cart/cart.model';
import { NotificationService } from '../../shared/notification.service';

describe('AppToolbar', () => {
  const baseConfig: TenantConfig = {
    slug: 'acme',
    name: 'Acme',
    primaryColor: '#123456',
    secondaryColor: '#abcdef',
    logoUrl: null,
    faviconUrl: null,
    headingFont: 'Roboto',
    bodyFont: 'Roboto',
    spacingUnitPx: 8,
    enabledModules: [],
  };

  function configure(options: {
    isAuthenticated?: boolean;
    isAdmin?: boolean;
    isMobile?: boolean;
    logout?: () => Promise<void>;
    cartItems?: CartItem[];
  }) {
    const {
      isAuthenticated = false,
      isAdmin = false,
      isMobile = false,
      logout = () => Promise.resolve(),
      cartItems = [],
    } = options;

    const notification = { success: vi.fn(), error: vi.fn() };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: { isAuthenticated: () => isAuthenticated, isAdmin: () => isAdmin, logout },
        },
        { provide: BreakpointObserver, useValue: { observe: () => of({ matches: isMobile }) } },
        { provide: NotificationService, useValue: notification },
        { provide: CartService, useValue: { items: { value: () => cartItems } } },
      ],
    });

    return notification;
  }

  function cartItem(quantity: number, id = `item-${quantity}-${Math.random()}`): CartItem {
    return { id, menuDishId: `dish-${id}`, menuDishName: 'Dish', unitPrice: 1, quantity };
  }

  function createFixture(config: Partial<TenantConfig> = {}) {
    const fixture = TestBed.createComponent(AppToolbar);
    TestBed.inject(TenantConfigService).setConfig({ ...baseConfig, ...config });
    fixture.detectChanges();
    return fixture;
  }

  /**
   * Opens the account menu so its (overlay-rendered, not a child of the toolbar's own DOM
   * subtree) items can be queried via `document`.
   */
  function openAccountMenu(fixture: ReturnType<typeof createFixture>): void {
    const trigger = fixture.debugElement.query(By.directive(MatMenuTrigger)).injector.get(MatMenuTrigger);
    trigger.openMenu();
    fixture.detectChanges();
  }

  /** Expands the mobile drawer's "Account" tree root so its children render. */
  function expandAccountTree(fixture: ReturnType<typeof createFixture>): void {
    (fixture.nativeElement.querySelector('[data-testid="drawer-account-tree-root"]') as HTMLElement).click();
    fixture.detectChanges();
  }

  it('renders the tenant logo when logoUrl is set', () => {
    configure({});
    const fixture = createFixture({ logoUrl: 'https://example.com/logo.png' });

    const logo = fixture.nativeElement.querySelector('[data-testid="toolbar-logo"]');
    expect(logo).toBeTruthy();
    expect(logo.getAttribute('src')).toBe('https://example.com/logo.png');
  });

  it('falls back to the tenant name when logoUrl is null', () => {
    configure({});
    const fixture = createFixture({ logoUrl: null });

    expect(fixture.nativeElement.querySelector('[data-testid="toolbar-tenant-name"]').textContent).toContain(
      'Acme',
    );
  });

  it('shows a nav button only for enabled modules, in a fixed order', () => {
    configure({});
    const fixture = createFixture({ enabledModules: ['Menu', 'Contact'] });

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="toolbar-nav-Menu"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="toolbar-nav-Contact"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="toolbar-nav-About us"]')).toBeNull();
    expect(el.querySelector('[data-testid="toolbar-nav-Info"]')).toBeNull();
  });

  it('always shows a single account control, with nothing from the menu visible until opened', () => {
    configure({ isAuthenticated: true });
    const fixture = createFixture();

    expect(fixture.nativeElement.querySelector('[data-testid="toolbar-account-menu-trigger"]')).toBeTruthy();
    expect(document.querySelector('[data-testid="toolbar-profile-link"]')).toBeNull();
    expect(document.querySelector('[data-testid="logout-button"]')).toBeNull();
  });

  it('shows no cart badge on Cart when the cart is empty (desktop dropdown)', () => {
    configure({ isAuthenticated: true, cartItems: [] });
    const fixture = createFixture();

    openAccountMenu(fixture);

    const cartLink = document.querySelector('[data-testid="toolbar-cart-link"]')!;
    expect(cartLink.classList.contains('mat-badge-hidden')).toBe(true);
  });

  it('shows a cart badge on Cart (not the account trigger) with the total item quantity', () => {
    configure({ isAuthenticated: true, cartItems: [cartItem(2), cartItem(3)] });
    const fixture = createFixture();

    const trigger = fixture.nativeElement.querySelector('[data-testid="toolbar-account-menu-trigger"]');
    expect(trigger.classList.contains('mat-badge')).toBe(false);

    openAccountMenu(fixture);
    const cartLink = document.querySelector('[data-testid="toolbar-cart-link"]')!;
    expect(cartLink.classList.contains('mat-badge-hidden')).toBe(false);
    expect(cartLink.querySelector('.mat-badge-content')!.textContent!.trim()).toBe('5');
  });

  it('shows Login and Register in the opened menu when signed out, and no Profile/Cart/Logout', () => {
    configure({ isAuthenticated: false });
    const fixture = createFixture();

    openAccountMenu(fixture);

    expect(document.querySelector('[data-testid="toolbar-login-link"]')).toBeTruthy();
    expect(document.querySelector('[data-testid="toolbar-register-link"]')).toBeTruthy();
    expect(document.querySelector('[data-testid="toolbar-profile-link"]')).toBeNull();
    expect(document.querySelector('[data-testid="toolbar-cart-link"]')).toBeNull();
    expect(document.querySelector('[data-testid="logout-button"]')).toBeNull();
  });

  it('shows Profile, Cart, and Logout in the opened menu when signed in, and no Login/Register', () => {
    configure({ isAuthenticated: true });
    const fixture = createFixture();

    openAccountMenu(fixture);

    expect(document.querySelector('[data-testid="toolbar-profile-link"]')).toBeTruthy();
    expect(document.querySelector('[data-testid="toolbar-cart-link"]')).toBeTruthy();
    expect(document.querySelector('[data-testid="logout-button"]')).toBeTruthy();
    expect(document.querySelector('[data-testid="toolbar-login-link"]')).toBeNull();
    expect(document.querySelector('[data-testid="toolbar-register-link"]')).toBeNull();
  });

  it('shows the Configuration link only for a signed-in admin', () => {
    configure({ isAuthenticated: true, isAdmin: false });
    let fixture = createFixture();
    expect(fixture.nativeElement.querySelector('[data-testid="configuration-link"]')).toBeNull();

    TestBed.resetTestingModule();
    configure({ isAuthenticated: true, isAdmin: true });
    fixture = createFixture();
    expect(fixture.nativeElement.querySelector('[data-testid="configuration-link"]')).toBeTruthy();
  });

  it('logs out, shows a success notification, and navigates to /login when Logout is activated', async () => {
    let loggedOut = false;
    const notification = configure({
      isAuthenticated: true,
      logout: async () => {
        loggedOut = true;
      },
    });
    const fixture = createFixture();
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    openAccountMenu(fixture);
    (document.querySelector('[data-testid="logout-button"]') as HTMLElement).click();
    await fixture.whenStable();

    expect(loggedOut).toBe(true);
    expect(notification.success).toHaveBeenCalledWith('Logged out successfully');
    expect(navigateSpy).toHaveBeenCalledWith('/login');
  });

  it('still navigates to /login and shows an error notification when logout fails', async () => {
    const notification = configure({
      isAuthenticated: true,
      logout: async () => {
        throw new Error('server error');
      },
    });
    const fixture = createFixture();
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    openAccountMenu(fixture);
    (document.querySelector('[data-testid="logout-button"]') as HTMLElement).click();
    await fixture.whenStable();

    expect(notification.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
    expect(notification.success).not.toHaveBeenCalled();
    expect(navigateSpy).toHaveBeenCalledWith('/login');
  });

  it('shows a top bar with inline nav on desktop and no drawer toggle', () => {
    configure({ isMobile: false });
    const fixture = createFixture({ enabledModules: ['Menu'] });

    const el = fixture.nativeElement;
    expect(el.querySelector('.desktop-nav')).toBeTruthy();
    expect(el.querySelector('[data-testid="toolbar-menu-toggle"]')).toBeNull();
  });

  it('shows a drawer toggle and no inline nav on mobile', () => {
    configure({ isMobile: true });
    const fixture = createFixture({ enabledModules: ['Menu'] });

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="toolbar-menu-toggle"]')).toBeTruthy();
    expect(el.querySelector('.desktop-nav')).toBeNull();
  });

  it('mobile: shows the collapsed Account tree instead of the dropdown trigger', () => {
    configure({ isMobile: true, isAuthenticated: true });
    const fixture = createFixture();

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="toolbar-account-menu-trigger"]')).toBeNull();
    expect(el.querySelector('[data-testid="drawer-account-tree"]')).toBeTruthy();
    // Children exist in the DOM (mat-tree's own nested-node pattern) but stay CSS-hidden until
    // the root is expanded.
    expect(el.querySelector('.tree-children-hidden')).toBeTruthy();
  });

  it('mobile: expanding Account reveals Login and Register when signed out', () => {
    configure({ isMobile: true, isAuthenticated: false });
    const fixture = createFixture();

    expandAccountTree(fixture);

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="drawer-tree-login"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="drawer-tree-register"]')).toBeTruthy();
  });

  it('mobile: expanding Account reveals Profile, Cart, and Logout when signed in', () => {
    configure({ isMobile: true, isAuthenticated: true });
    const fixture = createFixture();

    expandAccountTree(fixture);

    const el = fixture.nativeElement;
    expect(el.querySelector('.tree-children-hidden')).toBeNull();
    expect(el.querySelector('[data-testid="drawer-tree-profile"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="drawer-tree-cart"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="drawer-tree-logout"]')).toBeTruthy();
  });

  it('mobile: shows a cart badge on the Cart leaf only, not on Profile', () => {
    configure({ isMobile: true, isAuthenticated: true, cartItems: [cartItem(2), cartItem(1)] });
    const fixture = createFixture();

    expandAccountTree(fixture);

    const cartLeaf = fixture.nativeElement.querySelector('[data-testid="drawer-tree-cart"]');
    expect(cartLeaf.classList.contains('mat-badge-hidden')).toBe(false);
    expect(cartLeaf.querySelector('.mat-badge-content').textContent.trim()).toBe('3');

    const profileLeaf = fixture.nativeElement.querySelector('[data-testid="drawer-tree-profile"]');
    expect(profileLeaf.classList.contains('mat-badge')).toBe(false);
  });

  it('mobile: activating Logout in the tree signs out and navigates to /login', async () => {
    let loggedOut = false;
    const notification = configure({
      isMobile: true,
      isAuthenticated: true,
      logout: async () => {
        loggedOut = true;
      },
    });
    const fixture = createFixture();
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    expandAccountTree(fixture);
    (fixture.nativeElement.querySelector('[data-testid="drawer-tree-logout"]') as HTMLElement).click();
    await fixture.whenStable();

    expect(loggedOut).toBe(true);
    expect(notification.success).toHaveBeenCalledWith('Logged out successfully');
    expect(navigateSpy).toHaveBeenCalledWith('/login');
  });
});
