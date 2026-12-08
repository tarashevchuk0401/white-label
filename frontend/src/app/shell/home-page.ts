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
