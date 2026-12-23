import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { NgTemplateOutlet } from '@angular/common';
import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { map } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { ModuleEnabledDirective } from '../../core/tenant/module-enabled.directive';
import { NotificationService } from '../../shared/notification.service';
import { extractErrorMessage } from '../../shared/extract-error-message';

interface NavEntry {
  readonly moduleName: string;
  readonly label: string;
  readonly route: string;
}

// Fixed, ordered per proposal.md — Menu, About us, Contact, Info.
const NAV_ENTRIES: readonly NavEntry[] = [
  { moduleName: 'Menu', label: 'Menu', route: '/menu' },
  { moduleName: 'About us', label: 'About us', route: '/about-us' },
  { moduleName: 'Contact', label: 'Contact', route: '/contact' },
  { moduleName: 'Info', label: 'Info', route: '/info' },
];

/**
 * Persistent app-wide shell: a mat-toolbar + mat-sidenav responsive pair wrapping the routed
 * content (see design.md — "Toolbar is responsive via mat-sidenav + CDK BreakpointObserver").
 * Same branding/nav/auth content either way, just rendered via ngTemplateOutlet in two different
 * containers (inline in the desktop toolbar, stacked in the mobile drawer) rather than duplicated
 * as separate logic.
 */
@Component({
  selector: 'app-toolbar',
  imports: [
    RouterLink,
    NgTemplateOutlet,
    MatToolbarModule,
    MatSidenavModule,
    MatButtonModule,
    MatIconModule,
    ModuleEnabledDirective,
  ],
  templateUrl: './app-toolbar.html',
  styleUrl: './app-toolbar.scss',
})
export class AppToolbar {
  protected readonly tenantConfig = inject(TenantConfigService);
  protected readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly breakpointObserver = inject(BreakpointObserver);
  private readonly notification = inject(NotificationService);

  protected readonly navEntries = NAV_ENTRIES;

  protected readonly isMobile = toSignal(
    this.breakpointObserver.observe(Breakpoints.Handset).pipe(map((result) => result.matches)),
    { initialValue: false },
  );

  protected readonly drawerOpened = signal(false);

  protected toggleDrawer(): void {
    this.drawerOpened.update((opened) => !opened);
  }

  protected closeDrawer(): void {
    this.drawerOpened.set(false);
  }

  protected onDrawerOpenedChange(opened: boolean): void {
    this.drawerOpened.set(opened);
  }

  protected async logout(): Promise<void> {
    try {
      await this.authService.logout();
      this.notification.success('Logged out successfully');
    } catch (err) {
      this.notification.error(extractErrorMessage(err));
    } finally {
      this.closeDrawer();
      await this.router.navigateByUrl('/login');
    }
  }
}
