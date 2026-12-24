import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { CartPage } from './cart-page';
import { CartService } from '../../core/cart/cart.service';
import { OrderService } from '../../core/orders/order.service';
import { NotificationService } from '../../shared/notification.service';
import { CartItem } from '../../core/cart/cart.model';

describe('CartPage', () => {
  const items: CartItem[] = [
    { id: 'item-1', menuDishId: 'dish-1', menuDishName: 'Burger', unitPrice: 10, quantity: 2 },
    { id: 'item-2', menuDishId: 'dish-2', menuDishName: 'Fries', unitPrice: 5, quantity: 1 },
  ];

  function configure(options: {
    items?: CartItem[];
    updateQuantity?: (...args: unknown[]) => Promise<unknown>;
    removeItem?: (...args: unknown[]) => Promise<unknown>;
    checkout?: () => Promise<unknown>;
  } = {}) {
    const itemsValue = signal(options.items ?? items);
    const notification = { success: vi.fn(), error: vi.fn() };
    const cartService = {
      items: { value: itemsValue },
      updateQuantity: options.updateQuantity ?? vi.fn(() => Promise.resolve({})),
      removeItem: options.removeItem ?? vi.fn(() => Promise.resolve()),
    };
    const orderService = { checkout: options.checkout ?? vi.fn(() => Promise.resolve({})) };

    TestBed.configureTestingModule({
      providers: [
        { provide: CartService, useValue: cartService },
        { provide: OrderService, useValue: orderService },
        { provide: NotificationService, useValue: notification },
      ],
    });

    const fixture = TestBed.createComponent(CartPage);
    fixture.detectChanges();
    return { fixture, notification, cartService, orderService };
  }

  it('renders each item with its live name, price, quantity, and a running total', () => {
    const { fixture } = configure();
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="cart-item-item-1"]').textContent).toContain('Burger');
    expect(el.querySelector('[data-testid="cart-item-quantity-item-1"]').textContent.trim()).toBe('2');
    expect(el.querySelector('[data-testid="cart-item-subtotal-item-1"]').textContent).toContain('20');
    expect(el.querySelector('[data-testid="cart-total"]').textContent).toContain('25');
  });

  it('shows an empty-cart message and a disabled Order button when there are no items', () => {
    const { fixture } = configure({ items: [] });
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="cart-empty-message"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="cart-order-button"]')).toBeNull();
  });

  it('clicking + increases quantity via cartService.updateQuantity', async () => {
    const updateQuantity = vi.fn(() => Promise.resolve({}));
    const { fixture } = configure({ updateQuantity });

    fixture.nativeElement.querySelector('[data-testid="cart-item-increase-item-1"]').click();
    await fixture.whenStable();

    expect(updateQuantity).toHaveBeenCalledWith('item-1', { quantity: 3 });
  });

  it('clicking - decreases quantity via cartService.updateQuantity', async () => {
    const updateQuantity = vi.fn(() => Promise.resolve({}));
    const { fixture } = configure({ updateQuantity });

    fixture.nativeElement.querySelector('[data-testid="cart-item-decrease-item-1"]').click();
    await fixture.whenStable();

    expect(updateQuantity).toHaveBeenCalledWith('item-1', { quantity: 1 });
  });

  it('disables the - button once quantity reaches 1, rather than letting it go to 0', () => {
    const { fixture } = configure();

    // item-2 (Fries) starts at quantity 1.
    const decreaseButton = fixture.nativeElement.querySelector('[data-testid="cart-item-decrease-item-2"]');
    expect(decreaseButton.disabled).toBe(true);
  });

  it('removing an item calls cartService.removeItem', async () => {
    const removeItem = vi.fn(() => Promise.resolve());
    const { fixture } = configure({ removeItem });

    fixture.nativeElement.querySelector('[data-testid="cart-item-remove-item-1"]').click();
    await fixture.whenStable();

    expect(removeItem).toHaveBeenCalledWith('item-1');
  });

  it('ordering with items calls checkout and shows a success toast', async () => {
    const checkout = vi.fn(() => Promise.resolve({}));
    const { fixture, notification } = configure({ checkout });

    fixture.nativeElement.querySelector('[data-testid="cart-order-button"]').click();
    await fixture.whenStable();

    expect(checkout).toHaveBeenCalled();
    expect(notification.success).toHaveBeenCalledWith('Order placed successfully');
  });

  it('a failed order shows an error popup naming the item and leaves the cart displayed unchanged', async () => {
    const errorResponse = new HttpErrorResponse({
      error: { error: 'One or more items in your cart are no longer available.', menuDishIds: ['dish-1'] },
      status: 400,
    });
    const checkout = vi.fn(() => Promise.reject(errorResponse));
    const { fixture, notification } = configure({ checkout });

    fixture.nativeElement.querySelector('[data-testid="cart-order-button"]').click();
    await fixture.whenStable();

    expect(notification.error).toHaveBeenCalledWith(
      'No longer available: Burger. Please remove it from your cart.',
    );
    expect(fixture.nativeElement.querySelector('[data-testid="cart-item-item-1"]')).toBeTruthy();
  });
});
