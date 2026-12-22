import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { adminGuard } from './core/auth/admin.guard';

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
    path: '',
    loadComponent: () => import('./shell/home-page/home-page').then((m) => m.HomePage),
    canActivate: [authGuard],
  },
  {
    path: 'theme-settings',
    loadComponent: () =>
      import('./shell/theme-settings-page/theme-settings-page').then(
        (m) => m.ThemeSettingsPage,
      ),
    canActivate: [authGuard, adminGuard],
  },
  // Future pluggable feature modules register their own lazy routes here, each gated with
  // canMatch: [featureEnabledGuard('ModuleName')] — see core/routing/feature-enabled.guard.ts.
];
