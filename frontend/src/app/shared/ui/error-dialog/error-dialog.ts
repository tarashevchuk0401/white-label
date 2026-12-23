import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';

export interface ErrorDialogData {
  title: string;
  message: string;
}

/**
 * Minimal acknowledgement popup for a failed async operation — distinct from ConfirmDialog (which
 * asks yes/no) and from ErrorMessage (which is inline, field-adjacent validation text). See
 * design.md "A new NotificationService wraps MatSnackBar (success) and a new ErrorDialog (failure)".
 */
@Component({
  selector: 'app-error-dialog',
  imports: [MatDialogModule, MatButtonModule],
  templateUrl: './error-dialog.html',
})
export class ErrorDialog {
  protected readonly data = inject<ErrorDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<ErrorDialog>);

  protected close(): void {
    this.dialogRef.close();
  }
}
