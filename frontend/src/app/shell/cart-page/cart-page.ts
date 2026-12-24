import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { PageShell } from '../../shared/ui/page-shell/page-shell';
import { CartService } from '../../core/cart/cart.service';
import { OrderService } from '../../core/orders/order.service';
import { NotificationService } from '../../shared/notification.service';
import { extractErrorMessage } from '../../shared/extract-error-message';

/**
 * Real cart page: live item list (name/price read fresh from the cart resource, never a stored
 * snapshot), a -/+ quantity stepper (rather than a free-typed number input — easier to use and
 * can't be left blank mid-edit) and remove control, and an Order button that checks out and
 * relies on the cart resource's own reload (already empty on success) to clear the page — see
 * add-cart-and-orders/design.md Decisions 7-8.
 */
@Component({
  selector: 'app-cart-page',
  imports: [CurrencyPipe, MatButtonModule, MatIconModule, PageShell],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.scss',
})
export class CartPage {
  protected readonly cartService = inject(CartService);
  private readonly orderService = inject(OrderService);
  private readonly notification = inject(NotificationService);

  protected readonly total = computed(() =>
    this.cartService.items.value().reduce((sum, item) => sum + item.unitPrice * item.quantity, 0),
  );

  protected readonly placingOrder = signal(false);

  /** The quantity stepper never goes below 1 — removing an item entirely uses its own control. */
  protected async changeQuantity(itemId: string, newQuantity: number): Promise<void> {
    if (newQuantity < 1) {
      return;
    }
    try {
      await this.cartService.updateQuantity(itemId, { quantity: newQuantity });
      this.notification.success('Cart updated');
    } catch (err) {
      this.notification.error(extractErrorMessage(err));
    }
  }

  protected async onRemove(itemId: string): Promise<void> {
    try {
      await this.cartService.removeItem(itemId);
      this.notification.success('Item removed from cart');
    } catch (err) {
      this.notification.error(extractErrorMessage(err));
    }
  }

  protected async placeOrder(): Promise<void> {
    this.placingOrder.set(true);
    try {
      await this.orderService.checkout();
      this.notification.success('Order placed successfully');
    } catch (err) {
      this.notification.error(this.describeCheckoutError(err));
    } finally {
      this.placingOrder.set(false);
    }
  }

  /** Maps the server's rejected dish ids back to the names already shown in the cart. */
  private describeCheckoutError(err: unknown): string {
    if (err instanceof HttpErrorResponse) {
      const invalidIds = err.error?.menuDishIds as string[] | undefined;
      if (Array.isArray(invalidIds) && invalidIds.length > 0) {
        const names = this.cartService
          .items.value()
          .filter((item) => invalidIds.includes(item.menuDishId))
          .map((item) => item.menuDishName);
        if (names.length > 0) {
          return `No longer available: ${names.join(', ')}. Please remove ${names.length > 1 ? 'them' : 'it'} from your cart.`;
        }
      }
    }
    return extractErrorMessage(err);
  }
}
