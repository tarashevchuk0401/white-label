import { TestBed } from '@angular/core/testing';
import { ApplicationRef } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { OrderService } from './order.service';
import { CartService } from '../cart/cart.service';
import { Order } from './order.model';

describe('OrderService', () => {
  let service: OrderService;
  let httpMock: HttpTestingController;
  let cartReload: ReturnType<typeof vi.fn>;

  const order: Order = {
    id: 'order-1',
    status: 'Submitted',
    placedAt: '2026-12-24T00:00:00Z',
    items: [{ menuDishId: 'dish-1', menuDishName: 'Burger', unitPrice: 9.99, quantity: 2 }],
    total: 19.98,
  };

  beforeEach(() => {
    cartReload = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CartService, useValue: { items: { reload: cartReload } } },
      ],
    });
    service = TestBed.inject(OrderService);
    httpMock = TestBed.inject(HttpTestingController);
    TestBed.tick(); // flushes the orders resource's initial fetch effect
  });

  afterEach(() => httpMock.verify());

  it('fetches order history from GET /api/orders/me', async () => {
    httpMock.expectOne((r) => r.url.endsWith('/api/orders/me') && r.method === 'GET').flush([order]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.orders.value()).toEqual([order]);
  });

  it('checkout() POSTs to /api/orders and reloads the cart resource', async () => {
    httpMock.expectOne((r) => r.url.endsWith('/api/orders/me') && r.method === 'GET').flush([]);
    await TestBed.inject(ApplicationRef).whenStable();

    const checkoutPromise = service.checkout();
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/orders') && r.method === 'POST');
    req.flush(order);
    const result = await checkoutPromise;

    expect(result).toEqual(order);
    expect(cartReload).toHaveBeenCalledTimes(1);
  });
});
