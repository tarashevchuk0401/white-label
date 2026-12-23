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
    path: 'theme-settings',
    loadComponent: () =>
      import('./shell/theme-settings-page/theme-settings-page').then(
        (m) => m.ThemeSettingsPage,
      ),
    canActivate: [authGuard, adminGuard],
  },
  {
    path: 'menu',
    loadComponent: () => import('./core/menu/menu-page/menu-page').then((m) => m.MenuPage),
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
