import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { NgTemplateOutlet } from '@angular/common';
import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { NestedTreeControl } from '@angular/cdk/tree';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatBadgeModule } from '@angular/material/badge';
import { MatTreeModule } from '@angular/material/tree';
import { map } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { TenantConfigService } from '../../core/tenant/tenant-config.service';
import { ModuleEnabledDirective } from '../../core/tenant/module-enabled.directive';
import { CartService } from '../../core/cart/cart.service';
import { NotificationService } from '../../shared/notification.service';
import { extractErrorMessage } from '../../shared/extract-error-message';

interface NavEntry {
  readonly moduleName: string;
  readonly label: string;
  readonly route: string;
  /** Only ever rendered on mobile (see navButtonsTpl) — desktop's top bar stays text-only. */
  readonly icon: string;
}

// Fixed, ordered per proposal.md — Menu, About us, Contact, Info.
const NAV_ENTRIES: readonly NavEntry[] = [
  { moduleName: 'Menu', label: 'Menu', route: '/menu', icon: 'restaurant_menu' },
  { moduleName: 'About us', label: 'About us', route: '/about-us', icon: 'groups' },
  { moduleName: 'Contact', label: 'Contact', route: '/contact', icon: 'mail' },
  { moduleName: 'Info', label: 'Info', route: '/info', icon: 'info' },
];

/**
 * One node of the mobile drawer's account tree — a single expandable "Account" root (tap to
 * reveal its children) whose children depend on sign-in state, same entries the desktop dropdown
 * offers. `cartBadge` marks the one leaf (Cart) that shows the live item-count badge.
 */
interface AccountTreeNode {
  readonly label: string;
  readonly testId: string;
  readonly icon: string;
  readonly route?: string;
  readonly isLogout?: boolean;
  readonly cartBadge?: boolean;
  readonly children?: AccountTreeNode[];
}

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
    MatMenuModule,
    MatBadgeModule,
    MatTreeModule,
    ModuleEnabledDirective,
  ],
  templateUrl: './app-toolbar.html',
  styleUrl: './app-toolbar.scss',
})
export class AppToolbar {
  protected readonly tenantConfig = inject(TenantConfigService);
  protected readonly authService = inject(AuthService);
  protected readonly cartService = inject(CartService);
  private readonly router = inject(Router);
  private readonly breakpointObserver = inject(BreakpointObserver);
  private readonly notification = inject(NotificationService);

  protected readonly navEntries = NAV_ENTRIES;

  /** Total item quantity across the cart — shown as a badge next to Cart only, never elsewhere. */
  protected readonly cartItemCount = computed(() =>
    this.cartService.items.value().reduce((sum, item) => sum + item.quantity, 0),
  );

  /**
   * The mobile drawer's account tree: one "Account" branch, expanded on demand, whose children
   * are Login/Register when signed out or Profile/Cart/Logout when signed in — the same set the
   * desktop dropdown (`accountMenu`) offers, just inline in the drawer instead of an overlay menu
   * (opening a floating menu from inside an already-open drawer is redundant on mobile).
   */
  protected readonly accountTree = computed<AccountTreeNode[]>(() => [
    {
      label: 'Account',
      testId: 'drawer-account-tree-root',
      icon: 'account_circle',
      children: this.authService.isAuthenticated()
        ? [
            { label: 'Profile', testId: 'drawer-tree-profile', icon: 'person', route: '/profile' },
            { label: 'Cart', testId: 'drawer-tree-cart', icon: 'shopping_cart', route: '/cart', cartBadge: true },
            { label: 'Logout', testId: 'drawer-tree-logout', icon: 'logout', isLogout: true },
          ]
        : [
            { label: 'Login', testId: 'drawer-tree-login', icon: 'login', route: '/login' },
            { label: 'Register', testId: 'drawer-tree-register', icon: 'person_add', route: '/register' },
          ],
    },
  ]);

  protected readonly accountTreeControl = new NestedTreeControl<AccountTreeNode>((node) => node.children);

  protected hasTreeChildren = (_: number, node: AccountTreeNode): boolean => !!node.children?.length;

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
