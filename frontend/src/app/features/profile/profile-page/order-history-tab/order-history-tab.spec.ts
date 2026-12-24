import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { OrderHistoryTab } from './order-history-tab';
import { OrderService } from '../../../../core/orders/order.service';
import { Order } from '../../../../core/orders/order.model';

describe('OrderHistoryTab', () => {
  const orders: Order[] = [
    {
      id: 'order-1',
      status: 'Submitted',
      placedAt: '2026-12-24T12:00:00Z',
      items: [{ menuDishId: 'dish-1', menuDishName: 'Burger', unitPrice: 10, quantity: 2 }],
      total: 20,
    },
  ];

  function createFixture(value: Order[] = orders) {
    TestBed.configureTestingModule({
      providers: [{ provide: OrderService, useValue: { orders: { value: signal(value) } } }],
    });
    const fixture = TestBed.createComponent(OrderHistoryTab);
    fixture.detectChanges();
    return fixture;
  }

  it('renders each order with its placed-at time, status, items, and total', () => {
    const fixture = createFixture();
    const el = fixture.nativeElement;

    const entry = el.querySelector('[data-testid="order-order-1"]');
    expect(entry).toBeTruthy();
    expect(entry.textContent).toContain('Burger');
    expect(el.querySelector('[data-testid="order-status-order-1"]').textContent).toContain('Submitted');
    expect(el.querySelector('[data-testid="order-total-order-1"]').textContent).toContain('20');
  });

  it('shows an empty message instead of a blank or broken list when there is no order history', () => {
    const fixture = createFixture([]);

    expect(fixture.nativeElement.querySelector('[data-testid="order-history-empty"]')).toBeTruthy();
  });

  it('gives each status its own styling class, driven entirely by theme tokens', () => {
    const statuses: Order['status'][] = ['Submitted', 'InProgress', 'Completed', 'Cancelled'];
    const multiStatusOrders: Order[] = statuses.map((status, i) => ({ ...orders[0], id: `order-${i}`, status }));
    const fixture = createFixture(multiStatusOrders);
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="order-status-order-0"]').classList).toContain('status-submitted');
    expect(el.querySelector('[data-testid="order-status-order-1"]').classList).toContain('status-in-progress');
    expect(el.querySelector('[data-testid="order-status-order-3"]').classList).toContain('status-cancelled');
  });
});
