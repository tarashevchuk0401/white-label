import { inject } from '@angular/core';
import { AuthService } from './auth.service';

/**
 * Attempts a silent refresh on bootstrap, using whatever httpOnly refresh-token cookie the
 * browser already holds. Without this, reloading the page would always drop back to logged-out
 * (the access token lives only in memory) even with days left on a valid refresh token.
 * authService.refresh() already swallows a missing/expired cookie into a null token, so this
 * never throws and never blocks bootstrap on the common "not logged in yet" case.
 */
export async function initAuthSession(): Promise<void> {
  const authService = inject(AuthService);
  await authService.refresh();
}
