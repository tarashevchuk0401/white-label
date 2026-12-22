import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { LoginPage } from './login-page';
import { AuthService } from '../auth.service';

describe('LoginPage', () => {
  function configure(login: (email: string, password: string) => Promise<void>) {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: { login } }],
    });
  }

  function submit(fixture: ReturnType<typeof TestBed.createComponent>): void {
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
  }

  it('shows validation errors for an empty submission', () => {
    configure(() => Promise.resolve());
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();

    fixture.nativeElement.querySelector('[data-testid="login-email"]').dispatchEvent(new Event('blur'));
    fixture.nativeElement.querySelector('[data-testid="login-password"]').dispatchEvent(new Event('blur'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('mat-error')).toBeTruthy();
  });

  it('shows the server error when login fails', async () => {
    configure(async () => {
      throw new Error('invalid credentials');
    });
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ email: 'user@example.com', password: 'password123' });

    submit(fixture);
    await fixture.whenStable();
    fixture.detectChanges();

    const error = fixture.nativeElement.querySelector('[data-testid="login-error"]');
    expect(error?.textContent).toContain('Invalid email or password.');
  });

  it('navigates to / on successful login', async () => {
    configure(() => Promise.resolve());
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ email: 'user@example.com', password: 'password123' });
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    submit(fixture);
    await fixture.whenStable();

    expect(navigateSpy).toHaveBeenCalledWith('/');
  });
});
