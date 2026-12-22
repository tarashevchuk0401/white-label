import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { firstValueFrom } from 'rxjs';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

class FakeAuthService {
  accessToken: string | null = null;
  refreshResult: string | null = null;
  refreshCalls = 0;

  async refresh(): Promise<string | null> {
    this.refreshCalls++;
    return this.refreshResult;
  }
}

describe('authInterceptor', () => {
  let httpMock: HttpTestingController;
  let fakeAuthService: FakeAuthService;

  beforeEach(() => {
    fakeAuthService = new FakeAuthService();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: fakeAuthService },
      ],
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('attaches the bearer token when an access token is held', () => {
    fakeAuthService.accessToken = 'tok1';
    TestBed.inject(HttpClient).get('/api/thing').subscribe();

    const req = httpMock.expectOne('/api/thing');
    expect(req.request.headers.get('Authorization')).toBe('Bearer tok1');
    req.flush({});
  });

  it('refreshes once and retries the request on a 401', async () => {
    fakeAuthService.accessToken = 'expired';
    fakeAuthService.refreshResult = 'new-token';

    const resultPromise = firstValueFrom(TestBed.inject(HttpClient).get('/api/thing'));

    const firstReq = httpMock.expectOne('/api/thing');
    expect(firstReq.request.headers.get('Authorization')).toBe('Bearer expired');
    firstReq.flush({ message: 'expired' }, { status: 401, statusText: 'Unauthorized' });

    const retriedReq = await vi.waitFor(() => httpMock.expectOne('/api/thing'));
    expect(retriedReq.request.headers.get('Authorization')).toBe('Bearer new-token');
    retriedReq.flush({ ok: true });

    await expect(resultPromise).resolves.toEqual({ ok: true });
    expect(fakeAuthService.refreshCalls).toBe(1);
  });

  it('propagates the original 401 without retrying when refresh fails', async () => {
    fakeAuthService.accessToken = 'expired';
    fakeAuthService.refreshResult = null;

    const resultPromise = firstValueFrom(TestBed.inject(HttpClient).get('/api/thing'));

    const req = httpMock.expectOne('/api/thing');
    req.flush({ message: 'expired' }, { status: 401, statusText: 'Unauthorized' });

    await expect(resultPromise).rejects.toMatchObject({ status: 401 });
    expect(fakeAuthService.refreshCalls).toBe(1);
    httpMock.verify();
  });
});
