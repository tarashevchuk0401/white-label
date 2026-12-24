import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { authGuard } from './core/auth/auth.guard';
import { TenantConfigService } from './core/tenant/tenant-config.service';
import { TenantConfig } from './core/tenant/tenant-config.model';

describe('app.routes', () => {
  const baseConfig: TenantConfig = {
    slug: 'acme',
    name: 'Acme',
    primaryColor: '#000000',
    secondaryColor: '#ffffff',
    logoUrl: null,
    faviconUrl: null,
    headingFont: 'Roboto',
    bodyFont: 'Roboto',
    spacingUnitPx: 8,
    enabledModules: [],
  };

  function configure(enabledModules: string[]): void {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes)],
      teardown: { destroyAfterEach: true },
    });
    TestBed.inject(TenantConfigService).setConfig({ ...baseConfig, enabledModules });
  }

  it('does not match /menu when Menu is disabled', async () => {
    configure([]);
    await RouterTestingHarness.create('/menu');

    expect(TestBed.inject(Router).url).not.toBe('/menu');
  });

  it('matches /menu when Menu is enabled', async () => {
    configure(['Menu']);
    await RouterTestingHarness.create('/menu');

    expect(TestBed.inject(Router).url).toBe('/menu');
  });

  it('redirects the root path to /menu', async () => {
    configure(['Menu']);
    await RouterTestingHarness.create('/');

    expect(TestBed.inject(Router).url).toBe('/menu');
  });

  it('redirects an unmatched path to /menu', async () => {
    configure(['Menu']);
    await RouterTestingHarness.create('/this-route-does-not-exist');

    expect(TestBed.inject(Router).url).toBe('/menu');
  });

  it.each(['profile', 'cart'])('%s route is lazy-loaded, authGuard-only, and has no canMatch', (path) => {
    const route = routes.find((r) => r.path === path)!;

    expect(route).toBeTruthy();
    expect(route.loadComponent).toBeTruthy();
    expect(route.canActivate).toEqual([authGuard]);
    expect(route.canMatch).toBeUndefined();
  });
});
