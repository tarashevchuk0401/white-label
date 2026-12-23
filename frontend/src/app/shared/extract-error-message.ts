import { HttpErrorResponse } from '@angular/common/http';

const GENERIC_MESSAGE = 'Something went wrong. Please try again.';

/**
 * Prefers the backend's own `{ error: "..." }` body shape — the exact shape the Menu module's
 * `BadRequest(new { error = "..." })` responses already use — falling back to a generic message
 * for anything else (network failure, 500s, an unexpected body shape).
 */
export function extractErrorMessage(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    const message = err.error?.error;
    if (typeof message === 'string' && message.trim() !== '') {
      return message;
    }
  }

  return GENERIC_MESSAGE;
}
