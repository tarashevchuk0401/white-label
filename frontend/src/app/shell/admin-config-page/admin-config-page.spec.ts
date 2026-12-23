import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { MatDialog } from '@angular/material/dialog';
import { AdminConfigPage } from './admin-config-page';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { TenantConfig } from '../../core/tenant/tenant-config.model';
import { MenuService } from '../../features/menu/menu.service';

describe('AdminConfigPage', () => {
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

  function createFixture(enabledModules: string[]) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: MenuService,
          useValue: { categories: { value: () => [] }, dishes: { value: () => [] } },
        },
        { provide: MatDialog, useValue: { open: vi.fn() } },
      ],
    });
    TestBed.inject(TenantConfigService).setConfig({ ...baseConfig, enabledModules });
    const fixture = TestBed.createComponent(AdminConfigPage);
    fixture.detectChanges();
    return fixture;
  }

  function tabLabels(fixture: ReturnType<typeof createFixture>): string[] {
    return Array.from(fixture.nativeElement.querySelectorAll('[role="tab"]')).map((el) =>
      (el as HTMLElement).textContent!.trim(),
    );
  }

  it('always shows the Theme tab, even with no modules enabled', () => {
    const fixture = createFixture([]);

    expect(tabLabels(fixture)).toEqual(['Theme']);
  });

  it('shows Menu/About us/Info tabs only when their module is enabled', () => {
    const fixture = createFixture(['Menu', 'Info']);

    expect(tabLabels(fixture)).toEqual(['Theme', 'Menu', 'Info']);
  });

  it('shows every tab when every module is enabled', () => {
    const fixture = createFixture(['Menu', 'About us', 'Info']);

    expect(tabLabels(fixture)).toEqual(['Theme', 'Menu', 'About us', 'Info']);
  });
});
