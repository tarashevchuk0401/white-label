import { TestBed } from '@angular/core/testing';
import { ErrorMessage } from './error-message';

describe('ErrorMessage', () => {
  it('renders nothing when message is null', () => {
    TestBed.configureTestingModule({ imports: [ErrorMessage] });
    const fixture = TestBed.createComponent(ErrorMessage);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.error-message')).toBeNull();
  });

  it('renders the message and data-testid when set', () => {
    TestBed.configureTestingModule({ imports: [ErrorMessage] });
    const fixture = TestBed.createComponent(ErrorMessage);
    fixture.componentInstance.message = 'Invalid email or password.';
    fixture.componentInstance.testId = 'login-error';
    fixture.detectChanges();

    const el = fixture.nativeElement.querySelector('.error-message');
    expect(el?.textContent).toBe('Invalid email or password.');
    expect(el?.getAttribute('data-testid')).toBe('login-error');
  });
});
