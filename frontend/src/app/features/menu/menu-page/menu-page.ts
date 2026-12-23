import { Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MenuService } from '../menu.service';
import { PageShell } from '../../../shared/ui/page-shell/page-shell';

/**
 * Public menu-browsing page: fetches the tenant's categories/dishes once (via MenuService) and
 * filters client-side when a category is selected — see design.md "Menu page: fetch everything
 * once, filter client-side".
 */
@Component({
  selector: 'app-menu-page',
  imports: [CurrencyPipe, MatCardModule, MatButtonModule, PageShell],
  templateUrl: './menu-page.html',
  styleUrl: './menu-page.scss',
})
export class MenuPage {
  protected readonly menuService = inject(MenuService);

  protected readonly selectedCategoryId = signal<string | null>(null);

  protected readonly filteredDishes = computed(() => {
    const categoryId = this.selectedCategoryId();
    const dishes = this.menuService.dishes.value();
    return categoryId === null
      ? dishes
      : dishes.filter((dish) => dish.menuCategoryId === categoryId);
  });

  protected readonly selectedCategoryName = computed(() => {
    const categoryId = this.selectedCategoryId();
    if (categoryId === null) {
      return 'All';
    }
    return this.menuService.categories.value().find((category) => category.id === categoryId)?.name ?? '';
  });

  protected selectCategory(categoryId: string | null): void {
    this.selectedCategoryId.set(categoryId);
  }
}
