import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { AuthService } from '../core/auth/auth.service';
import { TenantConfigService } from '../core/tenant/tenant-config.service';

@Component({
  selector: 'app-home-page',
  imports: [MatButtonModule],
  template: `
    <h1 data-testid="home-heading">Welcome to {{ tenantConfig.config()?.name }}</h1>
    <p>You're signed in.</p>
    <button mat-stroked-button data-testid="logout-button" (click)="logout()">Sign out</button>

    @if (tenantConfig.config(); as config) {
      <section data-testid="theme-summary" class="theme-summary">
        <h2>Your theme</h2>

        <div class="theme-row">
          <span
            class="swatch"
            data-testid="theme-primary-color"
            [style.background-color]="config.primaryColor"
          ></span>
          <span>Primary: {{ config.primaryColor }}</span>
        </div>

        <div class="theme-row">
          <span
            class="swatch"
            data-testid="theme-secondary-color"
            [style.background-color]="config.secondaryColor"
          ></span>
          <span>Secondary: {{ config.secondaryColor }}</span>
        </div>

        <div class="theme-row">
          <span data-testid="theme-heading-font" class="font-sample heading-sample">
            {{ config.headingFont }}
          </span>
          <span>(heading font)</span>
        </div>

        <div class="theme-row">
          <span data-testid="theme-body-font" class="font-sample body-sample">
            {{ config.bodyFont }}
          </span>
          <span>(body font)</span>
        </div>

        <div class="theme-row">
          <span>Spacing unit: <span data-testid="theme-spacing-unit">{{ config.spacingUnitPx }}px</span></span>
        </div>
        <div class="spacing-demo" data-testid="theme-spacing-demo">
          <span class="spacing-box"></span>
          <span class="spacing-box"></span>
          <span class="spacing-box"></span>
        </div>
      </section>
    }
  `,
  styles: `
    .theme-summary {
      margin-top: var(--space-unit, 8px);
      display: flex;
      flex-direction: column;
      gap: var(--space-unit, 8px);
    }

    .theme-row {
      display: flex;
      align-items: center;
      gap: var(--space-unit, 8px);
    }

    .swatch {
      display: inline-block;
      width: 24px;
      height: 24px;
      border-radius: 4px;
      border: 1px solid rgba(0, 0, 0, 0.2);
    }

    .font-sample {
      font-size: 1.1rem;
    }

    .heading-sample {
      font-family: var(--font-heading);
    }

    .body-sample {
      font-family: var(--font-body);
    }

    .spacing-demo {
      display: flex;
      gap: var(--space-unit);
    }

    .spacing-box {
      width: var(--space-unit);
      height: var(--space-unit);
      background-color: var(--color-primary);
    }
  `,
})
export class HomePage {
  protected readonly tenantConfig = inject(TenantConfigService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected async logout(): Promise<void> {
    await this.authService.logout();
    await this.router.navigateByUrl('/login');
  }
}
