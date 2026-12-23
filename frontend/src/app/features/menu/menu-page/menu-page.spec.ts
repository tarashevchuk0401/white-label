import { TestBed } from '@angular/core/testing';
import { MenuPage } from './menu-page';
import { MenuService } from '../menu.service';
import { MenuCategory, MenuDish } from '../menu.model';

describe('MenuPage', () => {
  const categories: MenuCategory[] = [
    { id: 'cat-1', name: 'Starters' },
    { id: 'cat-2', name: 'Mains' },
  ];

  const dishes: MenuDish[] = [
    {
      id: 'dish-1',
      menuCategoryId: 'cat-1',
      name: 'Soup',
      description: 'Hot soup',
      price: 4.5,
      isAvailable: true,
      imageUrl: 'https://example.com/soup.jpg',
      weightGrams: 300,
    },
    {
      id: 'dish-2',
      menuCategoryId: 'cat-2',
      name: 'Steak',
      description: null,
      price: 19.99,
      isAvailable: false,
      imageUrl: 'https://example.com/steak.jpg',
      weightGrams: 250,
    },
  ];

  function createFixture() {
    TestBed.configureTestingModule({
      providers: [
        {
          provide: MenuService,
          useValue: {
            categories: { value: () => categories },
            dishes: { value: () => dishes },
          },
        },
      ],
    });
    const fixture = TestBed.createComponent(MenuPage);
    fixture.detectChanges();
    return fixture;
  }

  it('lists every category plus an "All" option', () => {
    const fixture = createFixture();
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="menu-category-all"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="menu-category-cat-1"]').textContent).toContain('Starters');
    expect(el.querySelector('[data-testid="menu-category-cat-2"]').textContent).toContain('Mains');
  });

  it('shows "All" as the heading when no category is selected, then the category name once one is', () => {
    const fixture = createFixture();
    expect(fixture.nativeElement.querySelector('[data-testid="menu-category-heading"]').textContent).toContain(
      'All',
    );

    fixture.nativeElement.querySelector('[data-testid="menu-category-cat-1"]').click();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="menu-category-heading"]').textContent).toContain(
      'Starters',
    );
  });

  it('shows every dish when no category is selected', () => {
    const fixture = createFixture();
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="menu-dish-dish-1"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="menu-dish-dish-2"]')).toBeTruthy();
  });

  it('filters dishes when a category is selected', () => {
    const fixture = createFixture();

    fixture.nativeElement.querySelector('[data-testid="menu-category-cat-1"]').click();
    fixture.detectChanges();

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="menu-dish-dish-1"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="menu-dish-dish-2"]')).toBeNull();
  });

  it('shows every dish again after selecting "All"', () => {
    const fixture = createFixture();
    fixture.nativeElement.querySelector('[data-testid="menu-category-cat-1"]').click();
    fixture.detectChanges();

    fixture.nativeElement.querySelector('[data-testid="menu-category-all"]').click();
    fixture.detectChanges();

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="menu-dish-dish-1"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="menu-dish-dish-2"]')).toBeTruthy();
  });

  it('shows an unavailable badge on an unavailable dish, without hiding it', () => {
    const fixture = createFixture();
    const el = fixture.nativeElement;

    const steakCard = el.querySelector('[data-testid="menu-dish-dish-2"]');
    expect(steakCard).toBeTruthy();
    expect(steakCard.querySelector('[data-testid="dish-unavailable-badge"]')).toBeTruthy();

    const soupCard = el.querySelector('[data-testid="menu-dish-dish-1"]');
    expect(soupCard.querySelector('[data-testid="dish-unavailable-badge"]')).toBeNull();
  });
});
