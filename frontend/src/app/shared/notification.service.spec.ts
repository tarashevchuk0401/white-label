import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatDialog } from '@angular/material/dialog';
import { NotificationService } from './notification.service';
import { ErrorDialog } from './ui/error-dialog/error-dialog';

describe('NotificationService', () => {
  function createService() {
    const snackBar = { open: vi.fn() };
    const dialog = { open: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        { provide: MatSnackBar, useValue: snackBar },
        { provide: MatDialog, useValue: dialog },
      ],
    });
    const service = TestBed.inject(NotificationService);
    return { service, snackBar, dialog };
  }

  it('opens a snack bar with the given message on success', () => {
    const { service, snackBar } = createService();

    service.success('Saved successfully');

    expect(snackBar.open).toHaveBeenCalledWith('Saved successfully', expect.any(String), expect.any(Object));
    expect(snackBar.open.mock.calls[0][0]).toBe('Saved successfully');
  });

  it('opens an ErrorDialog with the given message and a default title on error', () => {
    const { service, dialog } = createService();

    service.error('Could not save.');

    expect(dialog.open).toHaveBeenCalledWith(
      ErrorDialog,
      expect.objectContaining({ data: { title: 'Something went wrong', message: 'Could not save.' } }),
    );
  });

  it('opens an ErrorDialog with a custom title when provided', () => {
    const { service, dialog } = createService();

    service.error('Could not save.', 'Save failed');

    expect(dialog.open).toHaveBeenCalledWith(
      ErrorDialog,
      expect.objectContaining({ data: { title: 'Save failed', message: 'Could not save.' } }),
    );
  });
});
