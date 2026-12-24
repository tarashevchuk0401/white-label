import { Component, inject, linkedSignal, signal } from '@angular/core';
import { form, FormField, submit, maxLength } from '@angular/forms/signals';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ProfileService } from '../../../../core/profile/profile.service';
import { NotificationService } from '../../../../shared/notification.service';
import { extractErrorMessage } from '../../../../shared/extract-error-message';
import { ErrorMessage } from '../../../../shared/ui/error-message/error-message';

interface UserInfoModel {
  firstName: string;
  lastName: string;
  phoneNumber: string;
}

/**
 * Editable first name/last name/phone number, read-only email/role. The form model is derived
 * from ProfileService's resource via `linkedSignal` — it re-seeds whenever the server value
 * changes (a fresh load, or this component's own save writing the response back into the
 * resource — see design.md Decision 8) but keeps the user's in-progress edits in between.
 */
@Component({
  selector: 'app-user-info-tab',
  imports: [FormField, MatButtonModule, MatFormFieldModule, MatInputModule, ErrorMessage],
  templateUrl: './user-info-tab.html',
  styleUrl: './user-info-tab.scss',
})
export class UserInfoTab {
  protected readonly profileService = inject(ProfileService);
  private readonly notification = inject(NotificationService);

  protected readonly profileResource = this.profileService.profile;

  protected readonly model = linkedSignal<UserInfoModel>(() => {
    const profile = this.profileResource.hasValue() ? this.profileResource.value() : null;
    return {
      firstName: profile?.firstName ?? '',
      lastName: profile?.lastName ?? '',
      phoneNumber: profile?.phoneNumber ?? '',
    };
  });

  protected readonly userInfoForm = form(this.model, (s) => {
    maxLength(s.firstName, 100, { message: 'First name must be 100 characters or fewer' });
    maxLength(s.lastName, 100, { message: 'Last name must be 100 characters or fewer' });
    maxLength(s.phoneNumber, 30, { message: 'Phone number must be 30 characters or fewer' });
  });

  protected readonly saving = signal(false);

  protected onSubmit(): void {
    submit(this.userInfoForm, async () => {
      this.saving.set(true);
      try {
        await this.profileService.update({
          firstName: this.model().firstName,
          lastName: this.model().lastName,
          phoneNumber: this.model().phoneNumber,
        });
        this.notification.success('Profile saved successfully');
      } catch (err) {
        this.notification.error(extractErrorMessage(err));
      } finally {
        this.saving.set(false);
      }
    });
  }
}
