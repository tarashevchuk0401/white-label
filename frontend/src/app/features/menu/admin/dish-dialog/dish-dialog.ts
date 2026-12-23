import { Component, inject, signal } from '@angular/core';
import { form, FormField, required, submit } from '@angular/forms/signals';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MenuCategory, MenuDish } from '../../menu.model';

export interface DishDialogData {
  dish: MenuDish | null;
  categories: MenuCategory[];
}

export interface DishDialogResult {
  menuCategoryId: string;
  name: string;
  description: string | null;
  price: number;
  isAvailable: boolean;
  imageUrl: string | null;
  weightGrams: number;
}

/**
 * Create/edit dialog for a dish — one component for both modes (MAT_DIALOG_DATA.dish is null for
 * create), same shape as CategoryDialog. Required: name, price, menuCategoryId, weightGrams —
 * everything else optional, matching the backend's own minimal-validation stance (see design.md).
 */
@Component({
  selector: 'app-dish-dialog',
  imports: [
    FormField,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatCheckboxModule,
    MatDialogModule,
  ],
  templateUrl: './dish-dialog.html',
  styleUrl: './dish-dialog.scss',
})
export class DishDialog {
  protected readonly data = inject<DishDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject(MatDialogRef<DishDialog, DishDialogResult>);

  protected readonly isEditMode = this.data.dish !== null;

  protected readonly model = signal({
    menuCategoryId: this.data.dish?.menuCategoryId ?? '',
    name: this.data.dish?.name ?? '',
    description: this.data.dish?.description ?? '',
    price: this.data.dish?.price ?? 0,
    isAvailable: this.data.dish?.isAvailable ?? true,
    imageUrl: this.data.dish?.imageUrl ?? '',
    weightGrams: this.data.dish?.weightGrams ?? 0,
  });

  protected readonly dishForm = form(this.model, (s) => {
    required(s.menuCategoryId, { message: 'Category is required' });
    required(s.name, { message: 'Name is required' });
    required(s.price, { message: 'Price is required' });
    required(s.weightGrams, { message: 'Weight is required' });
  });

  protected toggleAvailable(checked: boolean): void {
    this.model.update((m) => ({ ...m, isAvailable: checked }));
  }

  protected onSubmit(): void {
    submit(this.dishForm, async () => {
      const value = this.model();
      this.dialogRef.close({
        menuCategoryId: value.menuCategoryId,
        name: value.name,
        description: value.description.trim() === '' ? null : value.description,
        price: Number(value.price),
        isAvailable: value.isAvailable,
        imageUrl: value.imageUrl.trim() === '' ? null : value.imageUrl,
        weightGrams: Number(value.weightGrams),
      });
    });
  }

  protected onCancel(): void {
    this.dialogRef.close();
  }
}
