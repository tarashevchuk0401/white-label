import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);

  let authedReq = req;

  if (authService.accessToken) {
    authedReq = authedReq.clone({
      setHeaders: { Authorization: `Bearer ${authService.accessToken}` },
    });
  }

  // Matches the backend's Development-only tenant-resolution fallback (see
  // TenantResolutionMiddleware) — set in environment.development.ts for local dev, and also in the
  // deployed dev environment's environment.ts until a custom domain makes subdomain-based
  // resolution possible there (see that file's comment).
  if (environment.devTenantHeader) {
    authedReq = authedReq.clone({
      setHeaders: { 'X-Tenant-Id': environment.devTenantHeader },
    });
  }

  return next(authedReq).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || !authService.accessToken) {
        return throwError(() => error);
      }

      // Access token expired mid-session: try the refresh cookie once, then retry.
      return from(authService.refresh()).pipe(
        switchMap((newAccessToken) => {
          if (!newAccessToken) {
            return throwError(() => error);
          }

          const retriedReq = req.clone({
            setHeaders: { Authorization: `Bearer ${newAccessToken}` },
          });
          return next(retriedReq);
        }),
      );
    }),
  );
};
