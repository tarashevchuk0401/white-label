import { CanMatchFn } from '@angular/router';
import { inject } from '@angular/core';
import { TenantConfigService } from '../tenant/tenant-config.service';

/**
 * Gates a lazy route behind the tenant's enabled-modules list — the frontend half of the same
 * per-tenant module gating the backend enforces via RequireModule. Declare every feature route
 * up front with `loadChildren`/`loadComponent` (still lazy — the chunk is never downloaded for a
 * disabled module) and add `canMatch: [featureEnabledGuard('ModuleName')]`.
 *
 * Synchronous by design: tenant-config was already fetched and applied during app bootstrap (see
 * tenant-init.ts), so it's available here without an extra round trip.
 */
export function featureEnabledGuard(moduleName: string): CanMatchFn {
  return () => inject(TenantConfigService).isModuleEnabled(moduleName);
}
