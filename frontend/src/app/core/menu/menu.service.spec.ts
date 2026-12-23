import { TestBed } from '@angular/core/testing';
import { ApplicationRef } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MenuService } from './menu.service';
import { MenuCategory, MenuDish } from './menu.model';

describe('MenuService', () => {
  let service: MenuService;
  let httpMock: HttpTestingController;

  async function flushInitialFetches(): Promise<void> {
    httpMock.expectOne((request) => request.url.endsWith('/api/menu/categories') && request.method === 'GET').flush([]);
    httpMock.expectOne((request) => request.url.endsWith('/api/menu/dishes') && request.method === 'GET').flush([]);
    await TestBed.inject(ApplicationRef).whenStable();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(MenuService);
    httpMock = TestBed.inject(HttpTestingController);
    TestBed.tick(); // flushes the resources' initial fetch effects
  });

  afterEach(() => httpMock.verify());

  it('fetches categories from /api/menu/categories and exposes them', async () => {
    const categories: MenuCategory[] = [{ id: 'cat-1', name: 'Starters' }];

    const req = httpMock.expectOne((request) => request.url.endsWith('/api/menu/categories'));
    expect(req.request.method).toBe('GET');
    req.flush(categories);
    httpMock.expectOne((request) => request.url.endsWith('/api/menu/dishes')).flush([]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.categories.value()).toEqual(categories);
  });

  it('fetches dishes from /api/menu/dishes and exposes them', async () => {
    const dishes: MenuDish[] = [
      {
        id: 'dish-1',
        menuCategoryId: 'cat-1',
        name: 'Burger',
        description: null,
        price: 9.99,
        isAvailable: true,
        imageUrl: 'https://example.com/burger.jpg',
        weightGrams: 350,
      },
    ];

    httpMock.expectOne((request) => request.url.endsWith('/api/menu/categories')).flush([]);
    const dishesReq = httpMock.expectOne((request) => request.url.endsWith('/api/menu/dishes'));
    expect(dishesReq.request.method).toBe('GET');
    dishesReq.flush(dishes);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.dishes.value()).toEqual(dishes);
  });

  it('createCategory POSTs and reloads categories', async () => {
    await flushInitialFetches();
    const created: MenuCategory = { id: 'cat-1', name: 'Starters' };

    const createPromise = service.createCategory({ name: 'Starters' });
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/menu/categories') && r.method === 'POST');
    expect(req.request.body).toEqual({ name: 'Starters' });
    req.flush(created);
    await createPromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/menu/categories') && r.method === 'GET').flush([created]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.categories.value()).toEqual([created]);
  });

  it('updateCategory PUTs and reloads categories', async () => {
    await flushInitialFetches();
    const updated: MenuCategory = { id: 'cat-1', name: 'Renamed' };

    const updatePromise = service.updateCategory('cat-1', { name: 'Renamed' });
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/menu/categories/cat-1') && r.method === 'PUT');
    expect(req.request.body).toEqual({ name: 'Renamed' });
    req.flush(updated);
    await updatePromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/menu/categories') && r.method === 'GET').flush([updated]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.categories.value()).toEqual([updated]);
  });

  it('deleteCategory DELETEs and reloads both categories and dishes', async () => {
    await flushInitialFetches();

    const deletePromise = service.deleteCategory('cat-1');
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/menu/categories/cat-1') && r.method === 'DELETE');
    req.flush(null);
    await deletePromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/menu/categories') && r.method === 'GET').flush([]);
    httpMock.expectOne((r) => r.url.endsWith('/api/menu/dishes') && r.method === 'GET').flush([]);
    await TestBed.inject(ApplicationRef).whenStable();
  });

  it('createDish POSTs and reloads dishes', async () => {
    await flushInitialFetches();
    const created: MenuDish = {
      id: 'dish-1',
      menuCategoryId: 'cat-1',
      name: 'Burger',
      description: null,
      price: 9.99,
      isAvailable: true,
      imageUrl: 'https://example.com/burger.jpg',
      weightGrams: 350,
    };

    const createPromise = service.createDish({
      menuCategoryId: 'cat-1',
      name: 'Burger',
      description: null,
      price: 9.99,
      isAvailable: true,
      imageUrl: null,
      weightGrams: 350,
    });
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/menu/dishes') && r.method === 'POST');
    req.flush(created);
    await createPromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/menu/dishes') && r.method === 'GET').flush([created]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.dishes.value()).toEqual([created]);
  });

  it('updateDish PUTs and reloads dishes', async () => {
    await flushInitialFetches();
    const updated: MenuDish = {
      id: 'dish-1',
      menuCategoryId: 'cat-2',
      name: 'Veggie Burger',
      description: null,
      price: 10.99,
      isAvailable: false,
      imageUrl: 'https://example.com/veggie.jpg',
      weightGrams: 300,
    };

    const updatePromise = service.updateDish('dish-1', {
      menuCategoryId: 'cat-2',
      name: 'Veggie Burger',
      description: null,
      price: 10.99,
      isAvailable: false,
      imageUrl: 'https://example.com/veggie.jpg',
      weightGrams: 300,
    });
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/menu/dishes/dish-1') && r.method === 'PUT');
    req.flush(updated);
    await updatePromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/menu/dishes') && r.method === 'GET').flush([updated]);
    await TestBed.inject(ApplicationRef).whenStable();

    expect(service.dishes.value()).toEqual([updated]);
  });

  it('deleteDish DELETEs and reloads dishes', async () => {
    await flushInitialFetches();

    const deletePromise = service.deleteDish('dish-1');
    const req = httpMock.expectOne((r) => r.url.endsWith('/api/menu/dishes/dish-1') && r.method === 'DELETE');
    req.flush(null);
    await deletePromise;
    TestBed.tick();

    httpMock.expectOne((r) => r.url.endsWith('/api/menu/dishes') && r.method === 'GET').flush([]);
    await TestBed.inject(ApplicationRef).whenStable();
  });
});
