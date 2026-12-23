import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { form, FormField, submit, required, email } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../auth.service';
import { PageShell } from '../../../shared/ui/page-shell/page-shell';
import { NotificationService } from '../../../shared/notification.service';
import { extractErrorMessage } from '../../../shared/extract-error-message';

@Component({
  selector: 'app-login-page',
  imports: [FormField, RouterLink, MatButtonModule, MatFormFieldModule, MatInputModule, PageShell],
  templateUrl: './login-page.html',
  styleUrl: './login-page.scss',
})
export class LoginPage {
  protected readonly model = signal({ email: '', password: '' });

  protected readonly loginForm = form(this.model, (s) => {
    required(s.email, { message: 'Email is required' });
    email(s.email, { message: 'Enter a valid email address' });
    required(s.password, { message: 'Password is required' });
  });

  protected readonly submitting = signal(false);

  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notification = inject(NotificationService);

  protected onSubmit(): void {
    submit(this.loginForm, async () => {
      this.submitting.set(true);
      try {
        await this.authService.login(this.model().email, this.model().password);
        this.notification.success('Logged in successfully');
        await this.router.navigateByUrl('/');
      } catch (err) {
        this.notification.error(extractErrorMessage(err));
      } finally {
        this.submitting.set(false);
      }
    });
  }
}
