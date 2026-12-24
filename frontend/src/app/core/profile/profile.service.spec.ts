import { TestBed } from '@angular/core/testing';
import { ApplicationRef } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ProfileService } from './profile.service';
import { Profile } from './profile.model';

describe('ProfileService', () => {
  let service: ProfileService;
  let httpMock: HttpTestingController;

  const profile: Profile = {
    id: 'user-1',
    email: 'user@example.com',
    role: 'Member',
    firstName: 'Jane',
    lastName: 'Doe',
    phoneNumber: '555-1234',
  };

  async function flushInitialFetch(value: Profile = profile): Promise<void> {
    httpMock.expectOne((request) => request.url.endsWith('/api/profile/me') && request.method === 'GET').flush(value);
    await TestBed.inject(ApplicationRef).whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ProfileService);
    httpMock = TestBed.inject(HttpTestingController);
    TestBed.tick(); // flushes the resource's initial fetch effect
  });

  afterEach(() => httpMock.verify());

  it('fetches the profile from GET /api/profile/me and exposes it', async () => {
    await flushInitialFetch();

    expect(service.profile.value()).toEqual(profile);
  });

  it('update() PUTs to /api/profile/me and replaces the resource value without re-fetching', async () => {
    await flushInitialFetch();
    const updated: Profile = { ...profile, firstName: 'Janet' };

    const updatePromise = service.update({ firstName: 'Janet', lastName: 'Doe', phoneNumber: '555-1234' });
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/profile/me') && r.method === 'PUT');
    expect(req.request.body).toEqual({ firstName: 'Janet', lastName: 'Doe', phoneNumber: '555-1234' });
    req.flush(updated);
    await updatePromise;
    TestBed.tick();

    // No further GET request should be pending — update() sets the resource value directly.
    httpMock.expectNone((r) => r.url.endsWith('/api/profile/me') && r.method === 'GET');
    expect(service.profile.value()).toEqual(updated);
  });
});
