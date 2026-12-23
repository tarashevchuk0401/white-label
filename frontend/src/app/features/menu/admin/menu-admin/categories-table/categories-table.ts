import { Component, inject } from '@angular/core';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDialog } from '@angular/material/dialog';
import { MenuService } from '../../../menu.service';
import { MenuCategory } from '../../../menu.model';
import { CategoryDialog } from '../../category-dialog/category-dialog';
import { ConfirmDialog } from '../../confirm-dialog/confirm-dialog';
import { NotificationService } from '../../../../../shared/notification.service';
import { extractErrorMessage } from '../../../../../shared/extract-error-message';

@Component({
  selector: 'app-categories-table',
  imports: [MatTableModule, MatButtonModule, MatIconModule],
  templateUrl: './categories-table.html',
  styleUrl: './categories-table.scss',
})
export class CategoriesTable {
  protected readonly menuService = inject(MenuService);
  private readonly dialog = inject(MatDialog);
  private readonly notification = inject(NotificationService);

  protected readonly displayedColumns = ['name', 'dishCount', 'actions'];

  protected dishCountFor(categoryId: string): number {
    return this.menuService.dishes.value().filter((dish) => dish.menuCategoryId === categoryId).length;
  }

  protected openCreateDialog(): void {
    this.dialog
      .open<CategoryDialog, MenuCategory | null, string>(CategoryDialog, { data: null })
      .afterClosed()
      .subscribe((name) => {
        if (name !== undefined) {
          this.menuService.createCategory({ name }).then(
            () => this.notification.success('Category created successfully'),
            (err) => this.notification.error(extractErrorMessage(err)),
          );
        }
      });
  }

  protected openEditDialog(category: MenuCategory): void {
    this.dialog
      .open<CategoryDialog, MenuCategory | null, string>(CategoryDialog, { data: category })
      .afterClosed()
      .subscribe((name) => {
        if (name !== undefined) {
          this.menuService.updateCategory(category.id, { name }).then(
            () => this.notification.success('Category updated successfully'),
            (err) => this.notification.error(extractErrorMessage(err)),
          );
        }
      });
  }

  protected confirmDelete(category: MenuCategory): void {
    const dishCount = this.dishCountFor(category.id);
    const message =
      dishCount > 0
        ? `Delete "${category.name}"? This will also delete ${dishCount} dish${dishCount === 1 ? '' : 'es'}.`
        : `Delete "${category.name}"?`;

    this.dialog
      .open(ConfirmDialog, { data: { title: 'Delete category', message } })
      .afterClosed()
      .subscribe((confirmed) => {
        if (confirmed) {
          this.menuService.deleteCategory(category.id).then(
            () => this.notification.success('Category deleted successfully'),
            (err) => this.notification.error(extractErrorMessage(err)),
          );
        }
      });
  }
}
