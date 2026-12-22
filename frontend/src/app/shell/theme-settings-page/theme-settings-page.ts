import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { environment } from '../../../environments/environment';
import { TenantConfig, TenantConfigUpdate } from '../../core/tenant/tenant-config.model';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { TenantThemeService } from '../../core/tenant/tenant-theme.service';
import { PageShell } from '../../shared/ui/page-shell/page-shell';
import { ErrorMessage } from '../../shared/ui/error-message/error-message';

function toEditable(config: TenantConfig): TenantConfigUpdate {
  return {
    name: config.name,
    primaryColor: config.primaryColor,
    secondaryColor: config.secondaryColor,
    logoUrl: config.logoUrl,
    faviconUrl: config.faviconUrl,
    headingFont: config.headingFont,
    bodyFont: config.bodyFont,
    spacingUnitPx: config.spacingUnitPx,
  };
}

/**
 * Raw-JSON theme editor, deliberately not a generated/validated form: the admin edits the whole
 * editable config as text and saves it as-is. No per-field validation beyond "is this valid
 * JSON" — see openspec/changes/add-tenant-theme-update-ui/design.md.
 */
@Component({
  selector: 'app-theme-settings-page',
  imports: [MatButtonModule, PageShell, ErrorMessage],
  templateUrl: './theme-settings-page.html',
  styleUrl: './theme-settings-page.scss',
})
export class ThemeSettingsPage {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;
  private readonly tenantConfigService = inject(TenantConfigService);
  private readonly tenantThemeService = inject(TenantThemeService);
  private readonly router = inject(Router);

  protected readonly draftText = signal('');
  protected readonly errorMessage = signal<string | null>(null);

  constructor() {
    const current = this.tenantConfigService.config();
    if (current) {
      this.draftText.set(JSON.stringify(toEditable(current), null, 2));
    }
  }

  protected onInput(event: Event): void {
    this.draftText.set((event.target as HTMLTextAreaElement).value);
  }

  protected async save(): Promise<void> {
    let parsed: unknown;
    try {
      parsed = JSON.parse(this.draftText());
    } catch {
      this.errorMessage.set('Not valid JSON — fix the syntax and try again.');
      return;
    }

    this.errorMessage.set(null);

    const updated = await firstValueFrom(
      this.http.put<TenantConfig>(`${this.baseUrl}/api/tenant-config`, parsed),
    );

    this.tenantConfigService.setConfig(updated);
    this.tenantThemeService.apply(updated);
    this.draftText.set(JSON.stringify(toEditable(updated), null, 2));
  }

  protected async goHome(): Promise<void> {
    await this.router.navigateByUrl('/');
  }
}
