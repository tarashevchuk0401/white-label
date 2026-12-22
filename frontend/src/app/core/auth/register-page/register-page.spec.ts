import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RegisterPage } from './register-page';
import { AuthService } from '../auth.service';

describe('RegisterPage', () => {
  function configure(authService: {
    register: (email: string, password: string) => Promise<void>;
    login: (email: string, password: string) => Promise<void>;
  }) {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    });
  }

  function submit(fixture: ReturnType<typeof TestBed.createComponent>): void {
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
  }

  it('shows validation errors for an empty submission', () => {
    configure({ register: () => Promise.resolve(), login: () => Promise.resolve() });
    const fixture = TestBed.createComponent(RegisterPage);
    fixture.detectChanges();

    fixture.nativeElement.querySelector('[data-testid="register-email"]').dispatchEvent(new Event('blur'));
    fixture.nativeElement
      .querySelector('[data-testid="register-password"]')
      .dispatchEvent(new Event('blur'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('mat-error')).toBeTruthy();
  });

  it('shows the server error when registration fails', async () => {
    configure({
      register: async () => {
        throw new Error('email already registered');
      },
      login: () => Promise.resolve(),
    });
    const fixture = TestBed.createComponent(RegisterPage);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ email: 'user@example.com', password: 'password123' });

    submit(fixture);
    await fixture.whenStable();
    fixture.detectChanges();

    const error = fixture.nativeElement.querySelector('[data-testid="register-error"]');
    expect(error?.textContent).toContain('Could not create an account');
  });

  it('registers, logs in, and navigates to / on success', async () => {
    let registered = false;
    let loggedIn = false;
    configure({
      register: async () => {
        registered = true;
      },
      login: async () => {
        loggedIn = true;
      },
    });
    const fixture = TestBed.createComponent(RegisterPage);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ email: 'user@example.com', password: 'password123' });
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    submit(fixture);
    await fixture.whenStable();

    expect(registered).toBe(true);
    expect(loggedIn).toBe(true);
    expect(navigateSpy).toHaveBeenCalledWith('/');
  });
});
