import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { HomePage } from './home-page';
import { AuthService } from '../../core/auth/auth.service';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { TenantConfig } from '../../core/tenant/tenant-config.model';

describe('HomePage', () => {
  const baseConfig: TenantConfig = {
    slug: 'acme',
    name: 'Acme',
    primaryColor: '#123456',
    secondaryColor: '#abcdef',
    logoUrl: null,
    faviconUrl: null,
    headingFont: 'Playfair Display',
    bodyFont: 'Lato',
    spacingUnitPx: 10,
    enabledModules: [],
  };

  function configure(isAdmin: boolean, logout: () => Promise<void> = () => Promise.resolve()) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { isAdmin: () => isAdmin, logout } },
      ],
    });
    TestBed.inject(TenantConfigService).setConfig(baseConfig);
  }

  it('renders the tenant name, colors, fonts, and spacing from the held config', () => {
    configure(false);
    const fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="home-heading"]').textContent).toContain('Acme');
    expect(el.querySelector('[data-testid="theme-primary-color"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="theme-heading-font"]').textContent).toContain(
      'Playfair Display',
    );
    expect(el.querySelector('[data-testid="theme-spacing-unit"]').textContent).toContain('10px');
  });

  it('shows the theme-settings link only when the user is Admin', () => {
    configure(false);
    let fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[data-testid="theme-settings-link"]')).toBeNull();

    TestBed.resetTestingModule();
    configure(true);
    fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();
    expect(
      fixture.nativeElement.querySelector('[data-testid="theme-settings-link"]'),
    ).toBeTruthy();
  });

  it('logs out and navigates to /login when sign-out is clicked', async () => {
    let loggedOut = false;
    configure(false, async () => {
      loggedOut = true;
    });
    const fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    fixture.nativeElement.querySelector('[data-testid="logout-button"]').click();
    await fixture.whenStable();

    expect(loggedOut).toBe(true);
    expect(navigateSpy).toHaveBeenCalledWith('/login');
  });
});
