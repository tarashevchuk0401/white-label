import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ErrorDialog, ErrorDialogData } from './error-dialog';

describe('ErrorDialog', () => {
  function createFixture(data: ErrorDialogData) {
    const dialogRef = { close: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: dialogRef },
      ],
    });
    const fixture = TestBed.createComponent(ErrorDialog);
    fixture.detectChanges();
    return { fixture, dialogRef };
  }

  it('renders the given title and message', () => {
    const { fixture } = createFixture({ title: 'Something went wrong', message: 'Could not save.' });
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="error-dialog-title"]').textContent).toContain(
      'Something went wrong',
    );
    expect(el.querySelector('[data-testid="error-dialog-message"]').textContent).toContain(
      'Could not save.',
    );
  });

  it('closes the dialog when Close is activated', () => {
    const { fixture, dialogRef } = createFixture({ title: 'Error', message: 'Failed.' });

    fixture.nativeElement.querySelector('[data-testid="error-dialog-close"]').click();

    expect(dialogRef.close).toHaveBeenCalledWith();
  });
});
