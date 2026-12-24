import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Profile, ProfileUpdate } from './profile.model';

/**
 * Fetches the caller's own profile once via `httpResource`. `update()` writes the server's
 * returned profile straight into the resource with `.set()` rather than calling `.reload()` — a
 * successful save shows server truth with no second round-trip, and a failed save leaves the
 * resource (and whatever the caller derives from it) untouched — see design.md Decision 8.
 */
@Injectable({ providedIn: 'root' })
export class ProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  readonly profile = httpResource<Profile>(() => `${this.baseUrl}/api/profile/me`);

  async update(request: ProfileUpdate): Promise<Profile> {
    const updated = await firstValueFrom(
      this.http.put<Profile>(`${this.baseUrl}/api/profile/me`, request),
    );
    this.profile.set(updated);
    return updated;
  }
}
