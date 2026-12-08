import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse } from './auth.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  // In-memory only — never localStorage — so an XSS payload can't read it off disk; the refresh
  // token that can mint a new one lives only in an httpOnly cookie the page can't touch either.
  private readonly _accessToken = signal<string | null>(null);

  readonly isAuthenticated = computed(() => this._accessToken() !== null);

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
