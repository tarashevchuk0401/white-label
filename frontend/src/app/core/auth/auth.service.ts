import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse } from './auth.models';

// Decodes the JWT payload we already fully trust (it's the same token used to authenticate every
// API call) without pulling in a JWT library for one field. Returns null on anything malformed
// rather than throwing, since a token should always be well-formed but this is still parsing
// untrusted-shaped input.
function decodeJwtPayload(token: string): Record<string, unknown> | null {
  const payload = token.split('.')[1];
  if (!payload) {
    return null;
  }
  try {
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
    const json = decodeURIComponent(
      atob(base64)
        .split('')
        .map((char) => `%${char.charCodeAt(0).toString(16).padStart(2, '0')}`)
        .join(''),
    );
    return JSON.parse(json);
  } catch {
    return null;
  }
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  // In-memory only — never localStorage — so an XSS payload can't read it off disk; the refresh
  // token that can mint a new one lives only in an httpOnly cookie the page can't touch either.
  private readonly _accessToken = signal<string | null>(null);

  readonly isAuthenticated = computed(() => this._accessToken() !== null);

  // The backend issues the role claim under the short type "role" (see TenantClaimTypes.Role),
  // not the default long ClaimTypes.Role URI, specifically so it can be read directly here.
  // ASP.NET Core serializes a single role as a string and multiple roles as a string array.
  readonly roles = computed<string[]>(() => {
    const token = this._accessToken();
    if (!token) {
      return [];
    }
    const role = decodeJwtPayload(token)?.['role'];
    if (role == null) {
      return [];
    }
    return Array.isArray(role) ? role : [role];
  });

  readonly isAdmin = computed(() => this.roles().includes('Admin'));

  get accessToken(): string | null {
    return this._accessToken();
  }

  async register(email: string, password: string): Promise<void> {
    await firstValueFrom(
      this.http.post(`${this.baseUrl}/api/auth/register`, { email, password }),
    );
  }

  async login(email: string, password: string): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<AuthResponse>(
        `${this.baseUrl}/api/auth/login`,
        { email, password },
        { withCredentials: true },
      ),
    );
    this._accessToken.set(response.accessToken);
  }

  /** Called by the auth interceptor when a request 401s with an expired access token. */
  async refresh(): Promise<string | null> {
    try {
      const response = await firstValueFrom(
        this.http.post<AuthResponse>(
          `${this.baseUrl}/api/auth/refresh`,
          {},
          { withCredentials: true },
        ),
      );
      this._accessToken.set(response.accessToken);
      return response.accessToken;
    } catch {
      this._accessToken.set(null);
      return null;
    }
  }

  async logout(): Promise<void> {
    try {
      await firstValueFrom(
        this.http.post(`${this.baseUrl}/api/auth/logout`, {}, { withCredentials: true }),
      );
    } finally {
      this._accessToken.set(null);
    }
  }
}
