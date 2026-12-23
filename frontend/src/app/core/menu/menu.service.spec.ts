import { TestBed } from '@angular/core/testing';
import { ApplicationRef } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { MenuService } from './menu.service';
import { MenuCategory, MenuDish } from './menu.model';

describe('MenuService', () => {
  let service: MenuService;
  let httpMock: HttpTestingController;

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
});
