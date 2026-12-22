import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuthService } from './auth.service';
import { AuthResponse } from './auth.models';

function fakeAccessToken(role: string | string[] | undefined): string {
  const payload = role === undefined ? {} : { role };
  const base64url = (value: string) =>
    btoa(value).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
  return `${base64url('{}')}.${base64url(JSON.stringify(payload))}.signature`;
}

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  async function loginWithToken(accessToken: string): Promise<void> {
    const loginPromise = service.login('user@example.com', 'password');
    const req = httpMock.expectOne((request) => request.url.endsWith('/api/auth/login'));
    req.flush({ accessToken, accessTokenExpiresAt: new Date().toISOString() } satisfies AuthResponse);
    await loginPromise;
  }

  it('reports isAdmin true and roles including Admin for a token with role "Admin"', async () => {
    await loginWithToken(fakeAccessToken('Admin'));

    expect(service.roles()).toEqual(['Admin']);
    expect(service.isAdmin()).toBe(true);
  });

  it('reports isAdmin false for a token with role "Member"', async () => {
    await loginWithToken(fakeAccessToken('Member'));

    expect(service.roles()).toEqual(['Member']);
    expect(service.isAdmin()).toBe(false);
  });

  it('reports isAdmin true when the token carries multiple roles including Admin', async () => {
    await loginWithToken(fakeAccessToken(['Member', 'Admin']));

    expect(service.roles()).toEqual(['Member', 'Admin']);
    expect(service.isAdmin()).toBe(true);
  });

  it('reports no roles and isAdmin false when logged out', () => {
    expect(service.roles()).toEqual([]);
    expect(service.isAdmin()).toBe(false);
  });
});
