import { TenantConfigService } from './tenant-config.service';
import { TenantConfig } from './tenant-config.model';

describe('TenantConfigService', () => {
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

  it('isModuleEnabled returns false before any config is set', () => {
    const service = new TenantConfigService();

    expect(service.isModuleEnabled('Billing')).toBe(false);
  });

  it('setConfig updates the held config signal', () => {
    const service = new TenantConfigService();

    service.setConfig(baseConfig);

    expect(service.config()).toEqual(baseConfig);
  });

  it('isModuleEnabled reflects the held config enabledModules list', () => {
    const service = new TenantConfigService();
    service.setConfig(baseConfig);

    expect(service.isModuleEnabled('Billing')).toBe(true);
    expect(service.isModuleEnabled('Reporting')).toBe(false);
  });
});
