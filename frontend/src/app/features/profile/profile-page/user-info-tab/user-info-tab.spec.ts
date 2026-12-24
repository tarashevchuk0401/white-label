import { TestBed } from '@angular/core/testing';
import { signal, WritableSignal } from '@angular/core';
import { UserInfoTab } from './user-info-tab';
import { ProfileService } from '../../../../core/profile/profile.service';
import { NotificationService } from '../../../../shared/notification.service';
import { Profile, ProfileUpdate } from '../../../../core/profile/profile.model';

type ResourceStatus = 'idle' | 'error' | 'loading' | 'reloading' | 'resolved' | 'local';

/** Minimal stand-in for httpResource's shape — just enough for UserInfoTab's own reads. */
function createFakeProfileResource(initial: Profile | null): {
  value: WritableSignal<Profile | undefined>;
  status: WritableSignal<ResourceStatus>;
  hasValue: () => boolean;
} {
  const value = signal<Profile | undefined>(initial ?? undefined);
  const status = signal<ResourceStatus>(initial ? 'resolved' : 'idle');
  return { value, status, hasValue: () => value() !== undefined };
}

describe('UserInfoTab', () => {
  const baseProfile: Profile = {
    id: 'user-1',
    email: 'user@example.com',
    role: 'Member',
    firstName: 'Jane',
    lastName: 'Doe',
    phoneNumber: '555-1234',
  };

  function configure(
    profile: Profile | null,
    update: (request: ProfileUpdate) => Promise<Profile>,
  ) {
    const resource = createFakeProfileResource(profile);
    const notification = { success: vi.fn(), error: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        { provide: ProfileService, useValue: { profile: resource, update } },
        { provide: NotificationService, useValue: notification },
      ],
    });
    return { resource, notification };
  }

  function submit(fixture: ReturnType<typeof TestBed.createComponent>): void {
    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
  }

  it('populates the editable fields from the fetched profile', () => {
    configure(baseProfile, () => Promise.resolve(baseProfile));
    const fixture = TestBed.createComponent(UserInfoTab);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="user-info-first-name"]').value).toBe('Jane');
    expect(fixture.nativeElement.querySelector('[data-testid="user-info-last-name"]').value).toBe('Doe');
    expect(fixture.nativeElement.querySelector('[data-testid="user-info-phone-number"]').value).toBe('555-1234');
  });

  it('renders email and role read-only, not as editable form fields', () => {
    configure(baseProfile, () => Promise.resolve(baseProfile));
    const fixture = TestBed.createComponent(UserInfoTab);
    fixture.detectChanges();

    const emailInput = fixture.nativeElement.querySelector('[data-testid="user-info-email"]');
    const roleInput = fixture.nativeElement.querySelector('[data-testid="user-info-role"]');
    expect(emailInput.value).toBe('user@example.com');
    expect(emailInput.disabled).toBe(true);
    expect(roleInput.value).toBe('Member');
    expect(roleInput.disabled).toBe(true);
    // Neither read-only field sits inside the submittable form.
    expect(fixture.nativeElement.querySelector('form').contains(emailInput)).toBe(false);
    expect(fixture.nativeElement.querySelector('form').contains(roleInput)).toBe(false);
  });

  it('saving sends the edited values', async () => {
    const update = vi.fn((request: ProfileUpdate) => Promise.resolve({ ...baseProfile, ...request }));
    configure(baseProfile, update);
    const fixture = TestBed.createComponent(UserInfoTab);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ firstName: 'Janet', lastName: 'Doe', phoneNumber: '555-9999' });

    submit(fixture);
    await fixture.whenStable();

    expect(update).toHaveBeenCalledWith({ firstName: 'Janet', lastName: 'Doe', phoneNumber: '555-9999' });
  });

  it('a successful save shows a success toast and reflects the server-returned values', async () => {
    const saved: Profile = { ...baseProfile, firstName: 'Janet' };
    const { resource, notification } = configure(baseProfile, () => {
      resource.value.set(saved);
      return Promise.resolve(saved);
    });
    const fixture = TestBed.createComponent(UserInfoTab);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ firstName: 'Janet', lastName: 'Doe', phoneNumber: '555-1234' });

    submit(fixture);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(notification.success).toHaveBeenCalledWith('Profile saved successfully');
    expect(fixture.nativeElement.querySelector('[data-testid="user-info-first-name"]').value).toBe('Janet');
  });

  it('a failed save shows an error popup and leaves the entered values in the form', async () => {
    const { notification } = configure(baseProfile, () => Promise.reject(new Error('save failed')));
    const fixture = TestBed.createComponent(UserInfoTab);
    fixture.detectChanges();
    fixture.componentInstance['model'].set({ firstName: 'Janet', lastName: 'Doe', phoneNumber: '555-9999' });

    submit(fixture);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(notification.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
    expect(fixture.nativeElement.querySelector('[data-testid="user-info-first-name"]').value).toBe('Janet');
  });

  it('a failed load shows the error component instead of an empty form', () => {
    const { resource } = configure(null, () => Promise.resolve(baseProfile));
    resource.status.set('error');
    const fixture = TestBed.createComponent(UserInfoTab);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="user-info-load-error"]')).toBeTruthy();
    expect(fixture.nativeElement.querySelector('form')).toBeFalsy();
  });
});
