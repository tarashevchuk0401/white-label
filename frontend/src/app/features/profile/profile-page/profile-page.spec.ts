import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { ProfilePage } from './profile-page';
import { ProfileService } from '../../../core/profile/profile.service';

describe('ProfilePage', () => {
  function createFixture() {
    const resource = {
      value: signal(undefined),
      status: signal('idle' as const),
      hasValue: () => false,
    };
    TestBed.configureTestingModule({
      providers: [{ provide: ProfileService, useValue: { profile: resource, update: vi.fn() } }],
    });
    const fixture = TestBed.createComponent(ProfilePage);
    fixture.detectChanges();
    return fixture;
  }

  function tabLabels(fixture: ReturnType<typeof createFixture>): string[] {
    return Array.from(fixture.nativeElement.querySelectorAll('[role="tab"]')).map((el) =>
      (el as HTMLElement).textContent!.trim(),
    );
  }

  it('shows both the User Info and History of orders tabs', () => {
    const fixture = createFixture();

    expect(tabLabels(fixture)).toEqual(['User Info', 'History of orders']);
  });

  it('selects the User Info tab initially', () => {
    const fixture = createFixture();

    const tabs = fixture.nativeElement.querySelectorAll('[role="tab"]');
    expect(tabs[0].getAttribute('aria-selected')).toBe('true');
    expect(tabs[1].getAttribute('aria-selected')).toBe('false');
  });
});
