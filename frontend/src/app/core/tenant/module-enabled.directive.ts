import { Directive, TemplateRef, ViewContainerRef, effect, inject, input } from '@angular/core';
import { TenantConfigService } from './tenant-config.service';

/**
 * Structural directive counterpart to featureEnabledGuard (core/routing/feature-enabled.guard.ts):
 * renders the host content only while the named module is enabled for the current tenant. Reactive
 * via effect() rather than a one-time check, so it stays correct if the tenant config signal is
 * ever updated after the initial render, consistent with every other piece of reactive state in
 * this codebase being signal-driven.
 */
@Directive({
  selector: '[appModuleEnabled]',
})
export class ModuleEnabledDirective {
  readonly appModuleEnabled = input.required<string>();

  private readonly templateRef = inject(TemplateRef<unknown>);
  private readonly viewContainerRef = inject(ViewContainerRef);
  private readonly tenantConfigService = inject(TenantConfigService);

  private hasView = false;

  constructor() {
    effect(() => {
      const shouldShow = this.tenantConfigService.isModuleEnabled(this.appModuleEnabled());

      if (shouldShow && !this.hasView) {
        this.viewContainerRef.createEmbeddedView(this.templateRef);
        this.hasView = true;
      } else if (!shouldShow && this.hasView) {
        this.viewContainerRef.clear();
        this.hasView = false;
      }
    });
  }
}
