import { Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MenuService } from '../menu.service';
import { PageShell } from '../../../shared/ui/page-shell/page-shell';
import { AuthService } from '../../../core/auth/auth.service';
import { CartService } from '../../../core/cart/cart.service';
import { NotificationService } from '../../../shared/notification.service';
import { extractErrorMessage } from '../../../shared/extract-error-message';

/**
 * Public menu-browsing page: fetches the tenant's categories/dishes once (via MenuService) and
 * filters client-side when a category is selected — see design.md "Menu page: fetch everything
 * once, filter client-side". Each available dish card also offers an Add to Cart action, shown
 * only when signed in (see add-cart-and-orders/design.md Decision 6) — Cart itself is already a
 * signed-in-only destination, so a signed-out visitor sees no cart affordance here at all.
 */
@Component({
  selector: 'app-menu-page',
  imports: [CurrencyPipe, MatCardModule, MatButtonModule, PageShell],
  templateUrl: './menu-page.html',
  styleUrl: './menu-page.scss',
})
export class MenuPage {
  protected readonly menuService = inject(MenuService);
  protected readonly authService = inject(AuthService);
  private readonly cartService = inject(CartService);
  private readonly notification = inject(NotificationService);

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

  protected async addToCart(menuDishId: string): Promise<void> {
    try {
      await this.cartService.addItem({ menuDishId });
      this.notification.success('Added to cart');
    } catch (err) {
      this.notification.error(extractErrorMessage(err));
    }
  }
}
