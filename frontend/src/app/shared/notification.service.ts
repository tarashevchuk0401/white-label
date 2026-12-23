import { Injectable, inject } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatDialog } from '@angular/material/dialog';
import { ErrorDialog, ErrorDialogData } from './ui/error-dialog/error-dialog';

const SUCCESS_DURATION_MS = 3000;
const DEFAULT_ERROR_TITLE = 'Something went wrong';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly snackBar = inject(MatSnackBar);
  private readonly dialog = inject(MatDialog);

  success(message: string): void {
    this.snackBar.open(message, 'Dismiss', { duration: SUCCESS_DURATION_MS });
  }

  error(message: string, title = DEFAULT_ERROR_TITLE): void {
    this.dialog.open<ErrorDialog, ErrorDialogData>(ErrorDialog, { data: { title, message } });
  }
}
