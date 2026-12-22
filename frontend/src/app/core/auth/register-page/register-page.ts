import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { form, FormField, submit, required, email, minLength } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../auth.service';
import { PageShell } from '../../../shared/ui/page-shell/page-shell';
import { ErrorMessage } from '../../../shared/ui/error-message/error-message';

@Component({
  selector: 'app-register-page',
  imports: [
    FormField,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    PageShell,
    ErrorMessage,
  ],
  templateUrl: './register-page.html',
  styleUrl: './register-page.scss',
})
export class RegisterPage {
  protected readonly model = signal({ email: '', password: '' });

  protected readonly registerForm = form(this.model, (s) => {
    required(s.email, { message: 'Email is required' });
    email(s.email, { message: 'Enter a valid email address' });
    required(s.password, { message: 'Password is required' });
    minLength(s.password, 8, { message: 'Password must be at least 8 characters' });
  });

  protected readonly submitting = signal(false);
  protected readonly serverError = signal<string | null>(null);

  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected onSubmit(): void {
    submit(this.registerForm, async () => {
      this.submitting.set(true);
      this.serverError.set(null);
      try {
        await this.authService.register(this.model().email, this.model().password);
        await this.authService.login(this.model().email, this.model().password);
        await this.router.navigateByUrl('/');
      } catch {
        this.serverError.set('Could not create an account with those details.');
      } finally {
        this.submitting.set(false);
      }
    });
  }
}
