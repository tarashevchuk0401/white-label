import { Injectable } from '@angular/core';
import { TenantConfig } from './tenant-config.model';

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

    document.title = config.name;

    if (config.faviconUrl) {
      const favicon = document.querySelector<HTMLLinkElement>('link[rel="icon"]');
      if (favicon) {
        favicon.href = config.faviconUrl;
      }
    }
  }
}
