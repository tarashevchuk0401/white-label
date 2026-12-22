import { TenantThemeService } from './tenant-theme.service';
import { TenantConfig } from './tenant-config.model';

describe('TenantThemeService', () => {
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

  afterEach(() => {
    document.getElementById('tenant-fonts')?.remove();
  });

  it('sets color, font, and spacing custom properties on the document root', () => {
    const service = new TenantThemeService();

    service.apply(baseConfig);

    const root = document.documentElement.style;
    expect(root.getPropertyValue('--color-primary')).toBe('#123456');
    expect(root.getPropertyValue('--color-secondary')).toBe('#abcdef');
    expect(root.getPropertyValue('--mat-sys-primary')).toBe('#123456');
    expect(root.getPropertyValue('--mat-sys-tertiary')).toBe('#abcdef');
    expect(root.getPropertyValue('--font-heading')).toBe('Playfair Display');
    expect(root.getPropertyValue('--font-body')).toBe('Lato');
    expect(root.getPropertyValue('--space-unit')).toBe('10px');
  });

  it('overrides the Material typography tokens that actually drive component/body text', () => {
    // --font-heading/--font-body alone aren't read by anything that renders real text — Material
    // components and the global body/heading styles consume these decomposed tokens instead
    // (see styles.scss). Regression coverage for the bug where only demo sample text picked up
    // the fonts while the rest of the app silently stayed on Material's build-time Roboto.
    const service = new TenantThemeService();

    service.apply(baseConfig);

    const root = document.documentElement.style;
    expect(root.getPropertyValue('--mat-sys-headline-large-font')).toBe('Playfair Display');
    expect(root.getPropertyValue('--mat-sys-title-medium-font')).toBe('Playfair Display');
    expect(root.getPropertyValue('--mat-sys-body-medium-font')).toBe('Lato');
    expect(root.getPropertyValue('--mat-sys-label-large-font')).toBe('Lato');
  });

  it('creates a Google Fonts stylesheet link requesting both fonts', () => {
    const service = new TenantThemeService();

    service.apply(baseConfig);

    const link = document.getElementById('tenant-fonts') as HTMLLinkElement;
    expect(link).not.toBeNull();
    expect(link.rel).toBe('stylesheet');
    expect(link.href).toContain('family=Playfair+Display');
    expect(link.href).toContain('family=Lato');
  });

  it('updates the existing font link instead of creating a second one when applied again', () => {
    const service = new TenantThemeService();
    service.apply(baseConfig);

    service.apply({ ...baseConfig, headingFont: 'Merriweather', bodyFont: 'Open Sans' });

    const links = document.querySelectorAll('#tenant-fonts');
    expect(links.length).toBe(1);
    expect((links[0] as HTMLLinkElement).href).toContain('family=Merriweather');
    expect((links[0] as HTMLLinkElement).href).toContain('family=Open+Sans');
  });
});
