import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ModuleEnabledDirective } from './module-enabled.directive';
import { TenantConfigService } from './tenant-config.service';
import { TenantConfig } from './tenant-config.model';

@Component({
  template: `<div *appModuleEnabled="'Menu'" data-testid="gated-content">Menu content</div>`,
  imports: [ModuleEnabledDirective],
})
class HostComponent {}

describe('ModuleEnabledDirective', () => {
  let fixture: ComponentFixture<HostComponent>;
  let tenantConfigService: TenantConfigService;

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

  beforeEach(() => {
    TestBed.configureTestingModule({});
    tenantConfigService = TestBed.inject(TenantConfigService);
    fixture = TestBed.createComponent(HostComponent);
  });

  it('renders the host content when the module is enabled', () => {
    tenantConfigService.setConfig({ ...baseConfig, enabledModules: ['Menu'] });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="gated-content"]')).not.toBeNull();
  });

  it('omits the host content when the module is disabled', () => {
    tenantConfigService.setConfig({ ...baseConfig, enabledModules: [] });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="gated-content"]')).toBeNull();
  });

  it('updates when the tenant config changes after the initial render', () => {
    tenantConfigService.setConfig({ ...baseConfig, enabledModules: [] });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[data-testid="gated-content"]')).toBeNull();

    tenantConfigService.setConfig({ ...baseConfig, enabledModules: ['Menu'] });
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="gated-content"]')).not.toBeNull();
  });
});
