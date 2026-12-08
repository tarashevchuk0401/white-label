import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { TenantConfig } from './tenant-config.model';
import { TenantConfigService } from './tenant-config.service';
import { TenantThemeService } from './tenant-theme.service';

/**
 * Fetches tenant-config once, directly via HttpClient, and blocks bootstrap on it.
 *
 * This is the one deliberate exception to "use httpResource/rxResource for data" — an app
 * initializer needs a Promise it can await before the app renders at all, which is a bootstrap
 * concern, not the ongoing reactive data-binding resource/httpResource are built for. Everything
 * fetched after bootstrap should prefer those instead.
 *
 * Passed directly to provideAppInitializer (not invoked here) so Angular calls inject() for us
 * inside a valid injection context during bootstrap.
 */
export async function initTenantConfig(): Promise<void> {
  const http = inject(HttpClient);
  const tenantConfigService = inject(TenantConfigService);
  const tenantThemeService = inject(TenantThemeService);

  const config = await firstValueFrom(
    http.get<TenantConfig>(`${environment.apiBaseUrl}/api/tenant-config`),
  );

  tenantConfigService.setConfig(config);
  tenantThemeService.apply(config);
}
