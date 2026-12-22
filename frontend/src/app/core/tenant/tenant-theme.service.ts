import { Injectable } from '@angular/core';
import { TenantConfig } from './tenant-config.model';

const TENANT_FONTS_LINK_ID = 'tenant-fonts';

// Material 3's type scale splits into two groups of roles (see Material's own typography docs):
// display/headline/title use the "headline" typeface, body/label use the "plain" typeface. Each
// role has its own `--mat-sys-<role>-font` custom property (decomposed from the `--mat-sys-<role>`
// shorthand, which also bundles weight/size/line-height — see styles.scss for why the shorthand
// itself isn't touched here). Material components that read the decomposed token pick this up;
// plain (non-Material) elements are handled in styles.scss instead.
const HEADING_FONT_ROLES = ['display-large', 'display-medium', 'display-small', 'headline-large', 'headline-medium', 'headline-small', 'title-large', 'title-medium', 'title-small'];
const BODY_FONT_ROLES = ['body-large', 'body-medium', 'body-small', 'label-large', 'label-medium', 'label-small'];

@Injectable({ providedIn: 'root' })
export class TenantThemeService {
  apply(config: TenantConfig): void {
    const root = document.documentElement.style;

    // Our own brand-neutral tokens, used by shared/ui components.
    root.setProperty('--color-primary', config.primaryColor);
    root.setProperty('--color-secondary', config.secondaryColor);

    // Material 3's system tokens are themselves plain CSS custom properties (see styles.scss),
    // so a single override is enough to rebrand Material components at runtime too — not a
    // pixel-perfect tonal palette the way mat.theme()'s build-time Sass would produce, but good
    // enough for a white-label starter, and avoids needing a separate build per tenant.
    root.setProperty('--mat-sys-primary', config.primaryColor);
    root.setProperty('--mat-sys-tertiary', config.secondaryColor);

    root.setProperty('--font-heading', config.headingFont);
    root.setProperty('--font-body', config.bodyFont);
    for (const role of HEADING_FONT_ROLES) {
      root.setProperty(`--mat-sys-${role}-font`, config.headingFont);
    }
    for (const role of BODY_FONT_ROLES) {
      root.setProperty(`--mat-sys-${role}-font`, config.bodyFont);
    }
    root.setProperty('--space-unit', `${config.spacingUnitPx}px`);
    this.applyFontStylesheet(config.headingFont, config.bodyFont);

    document.title = config.name;

    if (config.faviconUrl) {
      const favicon = document.querySelector<HTMLLinkElement>('link[rel="icon"]');
      if (favicon) {
        favicon.href = config.faviconUrl;
      }
    }
  }

  // Builds a Google Fonts css2 URL from the tenant's two fonts and swaps it into a single
  // managed <link>, so tenant-chosen fonts actually render without a per-tenant build.
  // encodeURIComponent guards against a font name injecting extra query parameters into the
  // URL; it does not validate that the string is a real font family (see design.md).
  private applyFontStylesheet(headingFont: string, bodyFont: string): void {
    const families = [headingFont, bodyFont]
      .map((font) => `family=${encodeURIComponent(font).replace(/%20/g, '+')}`)
      .join('&');
    const href = `https://fonts.googleapis.com/css2?${families}&display=swap`;

    let link = document.getElementById(TENANT_FONTS_LINK_ID) as HTMLLinkElement | null;
    if (!link) {
      link = document.createElement('link');
      link.id = TENANT_FONTS_LINK_ID;
      link.rel = 'stylesheet';
      document.head.appendChild(link);
    }
    link.href = href;
  }
}
