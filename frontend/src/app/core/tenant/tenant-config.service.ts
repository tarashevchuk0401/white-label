import { Injectable, signal } from '@angular/core';
import { TenantConfig } from './tenant-config.model';

@Injectable({ providedIn: 'root' })
export class TenantConfigService {
  private readonly _config = signal<TenantConfig | null>(null);

  readonly config = this._config.asReadonly();

  setConfig(config: TenantConfig): void {
    this._config.set(config);
  }

  isModuleEnabled(moduleName: string): boolean {
    return this._config()?.enabledModules.includes(moduleName) ?? false;
  }
}
