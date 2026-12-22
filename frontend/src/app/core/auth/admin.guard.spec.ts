import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideRouter } from '@angular/router';
import { adminGuard } from './admin.guard';
import { AuthService } from './auth.service';

describe('adminGuard', () => {
  function configure(isAdmin: boolean): void {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { isAdmin: () => isAdmin } },
      ],
    });
  }

  it('allows activation when the signed-in user is Admin', () => {
    configure(true);

    const result = TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never));

    expect(result).toBe(true);
  });

  it('redirects to / when the signed-in user is not Admin', () => {
    configure(false);

    const result = TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never));

    const router = TestBed.inject(Router);
    expect(result).toEqual(router.createUrlTree(['/']));
  });
});
