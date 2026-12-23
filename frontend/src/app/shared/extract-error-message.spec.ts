import { HttpErrorResponse } from '@angular/common/http';
import { extractErrorMessage } from './extract-error-message';

describe('extractErrorMessage', () => {
  it('returns the backend-provided message from an HttpErrorResponse', () => {
    const err = new HttpErrorResponse({
      error: { error: 'The referenced menu category does not exist for this tenant.' },
      status: 400,
    });

    expect(extractErrorMessage(err)).toBe(
      'The referenced menu category does not exist for this tenant.',
    );
  });

  it('falls back to a generic message for an HttpErrorResponse with no error.error string', () => {
    const err = new HttpErrorResponse({ error: {}, status: 500 });

    expect(extractErrorMessage(err)).toBe('Something went wrong. Please try again.');
  });

  it('falls back to a generic message for a network-level HttpErrorResponse', () => {
    const err = new HttpErrorResponse({ error: new ProgressEvent('error'), status: 0 });

    expect(extractErrorMessage(err)).toBe('Something went wrong. Please try again.');
  });

  it('falls back to a generic message for a non-HttpErrorResponse value', () => {
    expect(extractErrorMessage(new Error('boom'))).toBe('Something went wrong. Please try again.');
    expect(extractErrorMessage('boom')).toBe('Something went wrong. Please try again.');
    expect(extractErrorMessage(undefined)).toBe('Something went wrong. Please try again.');
  });
});
