import { Component, inject, signal } from '@angular/core';
import { form, FormField, required, submit } from '@angular/forms/signals';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MenuCategory } from '../../menu.model';

/**
 * Create/edit dialog for a menu category — one component for both modes, distinguished by
 * whether MAT_DIALOG_DATA is null (create) or an existing MenuCategory (edit). Closes with the
 * submitted name (or undefined on cancel); the caller decides whether to create or update — see
 * design.md "Categories and Dishes are two Material tables, each with its own create/update dialog".
 */
@Component({
  selector: 'app-category-dialog',
  imports: [FormField, MatButtonModule, MatFormFieldModule, MatInputModule, MatDialogModule],
  templateUrl: './category-dialog.html',
  styleUrl: './category-dialog.scss',
})
export class CategoryDialog {
  private readonly data = inject<MenuCategory | null>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<CategoryDialog, string>);

  protected readonly isEditMode = this.data !== null;

  protected readonly model = signal({ name: this.data?.name ?? '' });

  protected readonly categoryForm = form(this.model, (s) => {
    required(s.name, { message: 'Name is required' });
  });

  protected onSubmit(): void {
    submit(this.categoryForm, async () => {
      this.dialogRef.close(this.model().name);
    });
  }

  protected onCancel(): void {
    this.dialogRef.close();
  }
}
