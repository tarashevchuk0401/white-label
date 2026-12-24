import { TestBed } from '@angular/core/testing';
import { ApplicationRef } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CartService } from './cart.service';
import { CartItem } from './cart.model';
import { AuthService } from '../auth/auth.service';

describe('CartService', () => {
  let service: CartService;
  let httpMock: HttpTestingController;

  const item: CartItem = {
    id: 'item-1',
    menuDishId: 'dish-1',
    menuDishName: 'Burger',
    unitPrice: 9.99,
    quantity: 1,
  };

  async function flushInitialFetch(value: CartItem[] = [item]): Promise<void> {
    httpMock.expectOne((r) => r.url.endsWith('/api/cart/items') && r.method === 'GET').flush(value);
    await TestBed.inject(ApplicationRef).whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAuthenticated: () => true } },
      ],
    });
    service = TestBed.inject(CartService);
    httpMock = TestBed.inject(HttpTestingController);
    TestBed.tick(); // flushes the resource's initial fetch effect
  });

  afterEach(() => httpMock.verify());

  it('fetches cart items from GET /api/cart/items', async () => {
    await flushInitialFetch();

    expect(service.items.value()).toEqual([item]);
  });

  it('addItem() POSTs to /api/cart/items and reloads the cart', async () => {
    await flushInitialFetch([]);

    const addPromise = service.addItem({ menuDishId: 'dish-1' });
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/cart/items') && r.method === 'POST');
    expect(req.request.body).toEqual({ menuDishId: 'dish-1' });
    req.flush(item);
    await addPromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/cart/items') && r.method === 'GET').flush([item]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.items.value()).toEqual([item]);
  });

  it('updateQuantity() PUTs to /api/cart/items/:id and reloads the cart', async () => {
    await flushInitialFetch();
    const updated = { ...item, quantity: 3 };

    const updatePromise = service.updateQuantity('item-1', { quantity: 3 });
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/cart/items/item-1') && r.method === 'PUT');
    expect(req.request.body).toEqual({ quantity: 3 });
    req.flush(updated);
    await updatePromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/cart/items') && r.method === 'GET').flush([updated]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.items.value()).toEqual([updated]);
  });

  it('removeItem() DELETEs /api/cart/items/:id and reloads the cart', async () => {
    await flushInitialFetch();

    const removePromise = service.removeItem('item-1');
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/cart/items/item-1') && r.method === 'DELETE');
    req.flush(null);
    await removePromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/cart/items') && r.method === 'GET').flush([]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.items.value()).toEqual([]);
  });
});

describe('CartService (signed out)', () => {
  it('does not fetch the cart when the caller is signed out', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAuthenticated: () => false } },
      ],
    });
    const service = TestBed.inject(CartService);
    const httpMock = TestBed.inject(HttpTestingController);
    TestBed.tick();

    expect(service.items.value()).toEqual([]);
    httpMock.expectNone((r) => r.url.endsWith('/api/cart/items'));
    httpMock.verify();
  });
});
