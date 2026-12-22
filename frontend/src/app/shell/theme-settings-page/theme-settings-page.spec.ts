import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ThemeSettingsPage } from './theme-settings-page';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { TenantConfig } from '../../core/tenant/tenant-config.model';

describe('ThemeSettingsPage', () => {
  const baseConfig: TenantConfig = {
    slug: 'acme',
    name: 'Acme',
    primaryColor: '#111111',
    secondaryColor: '#222222',
    logoUrl: null,
    faviconUrl: null,
    headingFont: 'Roboto',
    bodyFont: 'Roboto',
    spacingUnitPx: 8,
    enabledModules: [],
  };

  let httpMock: HttpTestingController;

  function setTextareaValue(fixture: ReturnType<typeof TestBed.createComponent>, value: string): void {
    const textarea = fixture.nativeElement.querySelector(
      '[data-testid="theme-settings-json"]',
    ) as HTMLTextAreaElement;
    textarea.value = value;
    textarea.dispatchEvent(new Event('input'));
  }

  function clickSave(fixture: ReturnType<typeof TestBed.createComponent>): void {
    const button = fixture.nativeElement.querySelector(
      '[data-testid="theme-settings-save"]',
    ) as HTMLButtonElement;
    button.click();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    TestBed.inject(TenantConfigService).setConfig(baseConfig);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    document.getElementById('tenant-fonts')?.remove();
  });

  it('saves and re-applies the theme immediately on success', async () => {
    const fixture = TestBed.createComponent(ThemeSettingsPage);
    fixture.detectChanges();

    const updatedConfig: TenantConfig = { ...baseConfig, primaryColor: '#abcdef' };
    setTextareaValue(fixture, JSON.stringify({ ...updatedConfig }));
    clickSave(fixture);

    const req = httpMock.expectOne((r) => r.url.endsWith('/api/tenant-config') && r.method === 'PUT');
    req.flush(updatedConfig);
    await fixture.whenStable();

    expect(document.documentElement.style.getPropertyValue('--color-primary')).toBe('#abcdef');
    expect(TestBed.inject(TenantConfigService).config()?.primaryColor).toBe('#abcdef');
  });

  it('blocks submission and shows an error when the input is not valid JSON', async () => {
    const fixture = TestBed.createComponent(ThemeSettingsPage);
    fixture.detectChanges();

    setTextareaValue(fixture, 'not valid json');
    clickSave(fixture);
    await fixture.whenStable();
    fixture.detectChanges();

    httpMock.expectNone((r) => r.url.endsWith('/api/tenant-config'));
    const error = fixture.nativeElement.querySelector('[data-testid="theme-settings-error"]');
    expect(error?.textContent).toContain('Not valid JSON');
  });
});
