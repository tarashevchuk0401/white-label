import { Component, Input } from '@angular/core';

/**
 * Consistent presentation for a server/validation error string. Renders nothing when `message`
 * is null, so callers can bind it directly to a nullable error signal. See design.md Decision 2.
 */
@Component({
  selector: 'app-error-message',
  templateUrl: './error-message.html',
  styleUrl: './error-message.scss',
})
export class ErrorMessage {
  @Input() message: string | null = null;
  @Input() testId: string | null = null;
}
