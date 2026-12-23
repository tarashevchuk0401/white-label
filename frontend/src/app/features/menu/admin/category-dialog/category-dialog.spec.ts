import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { CategoryDialog } from './category-dialog';
import { MenuCategory } from '../../menu.model';

describe('CategoryDialog', () => {
  function createFixture(data: MenuCategory | null) {
    const dialogRef = { close: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: dialogRef },
      ],
    });
    const fixture = TestBed.createComponent(CategoryDialog);
    fixture.detectChanges();
    return { fixture, dialogRef };
  }

  it('pre-fills the name when editing an existing category', () => {
    const { fixture } = createFixture({ id: 'cat-1', name: 'Starters' });

    const input: HTMLInputElement = fixture.nativeElement.querySelector(
      '[data-testid="category-dialog-name"]',
    );
    expect(input.value).toBe('Starters');
  });

  it('starts empty when creating a new category', () => {
    const { fixture } = createFixture(null);

    const input: HTMLInputElement = fixture.nativeElement.querySelector(
      '[data-testid="category-dialog-name"]',
    );
    expect(input.value).toBe('');
  });

  it('closes with the submitted name', async () => {
    const { fixture, dialogRef } = createFixture(null);
    const input: HTMLInputElement = fixture.nativeElement.querySelector(
      '[data-testid="category-dialog-name"]',
    );
    input.value = 'Desserts';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(dialogRef.close).toHaveBeenCalledWith('Desserts');
  });

  it('does not close/submit when the name is empty', async () => {
    const { fixture, dialogRef } = createFixture(null);

    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(dialogRef.close).not.toHaveBeenCalled();
  });

  it('closes with no value on cancel', () => {
    const { fixture, dialogRef } = createFixture(null);

    fixture.nativeElement.querySelector('[data-testid="category-dialog-cancel"]').click();

    expect(dialogRef.close).toHaveBeenCalledWith();
  });
});
