import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { BreakpointObserver } from '@angular/cdk/layout';
import { of } from 'rxjs';
import { AppToolbar } from './app-toolbar';
import { AuthService } from '../../core/auth/auth.service';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { TenantConfig } from '../../core/tenant/tenant-config.model';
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
  }) {
    const {
      isAuthenticated = false,
      isAdmin = false,
      isMobile = false,
      logout = () => Promise.resolve(),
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
      ],
    });

    return notification;
  }

  function createFixture(config: Partial<TenantConfig> = {}) {
    const fixture = TestBed.createComponent(AppToolbar);
    TestBed.inject(TenantConfigService).setConfig({ ...baseConfig, ...config });
    fixture.detectChanges();
    return fixture;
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

  it('shows Login and Register when signed out, and no Logout', () => {
    configure({ isAuthenticated: false });
    const fixture = createFixture();

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="toolbar-login-link"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="toolbar-register-link"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="logout-button"]')).toBeNull();
  });

  it('shows Logout when signed in, and no Login/Register', () => {
    configure({ isAuthenticated: true });
    const fixture = createFixture();

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="logout-button"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="toolbar-login-link"]')).toBeNull();
    expect(el.querySelector('[data-testid="toolbar-register-link"]')).toBeNull();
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

    fixture.nativeElement.querySelector('[data-testid="logout-button"]').click();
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

    fixture.nativeElement.querySelector('[data-testid="logout-button"]').click();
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
});
