import { TestBed } from '@angular/core/testing';
import { featureEnabledGuard } from './feature-enabled.guard';
import { TenantConfigService } from '../tenant/tenant-config.service';
import { TenantConfig } from '../tenant/tenant-config.model';

describe('featureEnabledGuard', () => {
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
    enabledModules: ['Billing'],
  };

  beforeEach(() => {
    TestBed.configureTestingModule({});
    TestBed.inject(TenantConfigService).setConfig(baseConfig);
  });

  it('matches when the module is enabled for the tenant', () => {
    const result = TestBed.runInInjectionContext(() =>
      featureEnabledGuard('Billing')({} as never, [], {} as never),
    );

    expect(result).toBe(true);
  });

  it('does not match when the module is not enabled for the tenant', () => {
    const result = TestBed.runInInjectionContext(() =>
      featureEnabledGuard('Reporting')({} as never, [], {} as never),
    );

    expect(result).toBe(false);
  });
});
