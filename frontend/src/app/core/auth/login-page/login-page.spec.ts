import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { LoginPage } from './login-page';
import { AuthService } from '../auth.service';
import { NotificationService } from '../../../shared/notification.service';

describe('LoginPage', () => {
  function configure(login: (email: string, password: string) => Promise<void>) {
    const notification = { success: vi.fn(), error: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { login } },
        { provide: NotificationService, useValue: notification },
      ],
    });
    return { notification };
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

  it('shows a notification error when login fails', async () => {
    const { notification } = configure(async () => {
      throw new Error('invalid credentials');
    });
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ email: 'user@example.com', password: 'password123' });

    submit(fixture);
    await fixture.whenStable();

    expect(notification.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
  });

  it('shows a success notification and navigates to / on successful login', async () => {
    const { notification } = configure(() => Promise.resolve());
    const fixture = TestBed.createComponent(LoginPage);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ email: 'user@example.com', password: 'password123' });
    const router = TestBed.inject(Router);
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    submit(fixture);
    await fixture.whenStable();

    expect(notification.success).toHaveBeenCalledWith('Logged in successfully');
    expect(navigateSpy).toHaveBeenCalledWith('/');
  });
});
