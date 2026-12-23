import { Component, inject } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog } from '@angular/material/dialog';
import { MenuService } from '../../menu.service';
import { MenuDish } from '../../menu.model';
import { DishDialog, DishDialogData, DishDialogResult } from '../../dish-dialog/dish-dialog';
import { ConfirmDialog } from '../../confirm-dialog/confirm-dialog';

@Component({
  selector: 'app-dishes-table',
  imports: [CurrencyPipe, MatTableModule, MatButtonModule, MatIconModule],
  templateUrl: './dishes-table.html',
  styleUrl: './dishes-table.scss',
})
export class DishesTable {
  protected readonly menuService = inject(MenuService);
  private readonly dialog = inject(MatDialog);

  protected readonly displayedColumns = [
    'image',
    'name',
    'category',
    'price',
    'weight',
    'available',
    'actions',
  ];

  protected categoryNameFor(categoryId: string): string {
    return this.menuService.categories.value().find((category) => category.id === categoryId)?.name ?? '';
  }

  protected openCreateDialog(): void {
    this.openDishDialog(null);
  }

  protected openEditDialog(dish: MenuDish): void {
    this.openDishDialog(dish);
  }

  private openDishDialog(dish: MenuDish | null): void {
    this.dialog
      .open<DishDialog, DishDialogData, DishDialogResult>(DishDialog, {
        data: { dish, categories: this.menuService.categories.value() },
      })
      .afterClosed()
      .subscribe((result) => {
        if (result === undefined) {
          return;
        }
        if (dish === null) {
          void this.menuService.createDish(result);
        } else {
          void this.menuService.updateDish(dish.id, { ...result, imageUrl: result.imageUrl ?? dish.imageUrl });
        }
      });
  }

  protected confirmDelete(dish: MenuDish): void {
    this.dialog
      .open(ConfirmDialog, {
        data: { title: 'Delete dish', message: `Delete "${dish.name}"?` },
      })
      .afterClosed()
      .subscribe((confirmed) => {
        if (confirmed) {
          void this.menuService.deleteDish(dish.id);
        }
      });
  }
}
