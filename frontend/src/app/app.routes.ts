import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { adminGuard } from './core/auth/admin.guard';
import { featureEnabledGuard } from './core/routing/feature-enabled.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./core/auth/login-page/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./core/auth/register-page/register-page').then((m) => m.RegisterPage),
  },
  {
    path: 'configuration',
    loadComponent: () =>
      import('./shell/admin-config-page/admin-config-page').then((m) => m.AdminConfigPage),
    canActivate: [authGuard, adminGuard],
  },
  // Profile and Cart are account surfaces, not tenant modules — no tenant's enabledModules list
  // has a "Profile" or "Cart" entry, so these are deliberately canActivate (authGuard) rather than
  // the canMatch(featureEnabledGuard(...)) every module route below uses; gating them on a
  // nonexistent module would make them unreachable for every tenant. See design.md Decision 10.
  {
    path: 'profile',
    loadComponent: () =>
      import('./features/profile/profile-page/profile-page').then((m) => m.ProfilePage),
    canActivate: [authGuard],
  },
  {
    path: 'cart',
    loadComponent: () => import('./shell/cart-page/cart-page').then((m) => m.CartPage),
    canActivate: [authGuard],
  },
  {
    path: 'menu',
    loadComponent: () => import('./features/menu/menu-page/menu-page').then((m) => m.MenuPage),
    canMatch: [featureEnabledGuard('Menu')],
  },
  {
    path: 'about-us',
    loadComponent: () =>
      import('./shell/about-us-page/about-us-page').then((m) => m.AboutUsPage),
    canMatch: [featureEnabledGuard('About us')],
  },
  {
    path: 'contact',
    loadComponent: () => import('./shell/contact-page/contact-page').then((m) => m.ContactPage),
    canMatch: [featureEnabledGuard('Contact')],
  },
  {
    path: 'info',
    loadComponent: () => import('./shell/info-page/info-page').then((m) => m.InfoPage),
    canMatch: [featureEnabledGuard('Info')],
  },
  // Menu is the app's default and fallback destination — see design.md "Menu is the default and
  // fallback route via plain redirectTo". If Menu is disabled for a tenant, this redirect's
  // target fails canMatch and nothing renders; that's an accepted gap, not handled further here.
  { path: '', pathMatch: 'full', redirectTo: 'menu' },
  { path: '**', redirectTo: 'menu' },
];
