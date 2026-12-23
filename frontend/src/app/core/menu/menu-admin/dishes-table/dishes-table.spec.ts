import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { DishesTable } from './dishes-table';
import { MenuService } from '../../menu.service';
import { MenuCategory, MenuDish } from '../../menu.model';
import { DishDialogResult } from '../../dish-dialog/dish-dialog';

describe('DishesTable', () => {
  const categories: MenuCategory[] = [
    { id: 'cat-1', name: 'Starters' },
    { id: 'cat-2', name: 'Mains' },
  ];

  const dish: MenuDish = {
    id: 'dish-1',
    menuCategoryId: 'cat-1',
    name: 'Soup',
    description: null,
    price: 4.5,
    isAvailable: true,
    imageUrl: 'https://example.com/soup.jpg',
    weightGrams: 300,
  };

  function createFixture(dialogResult: unknown) {
    const menuServiceStub = {
      categories: { value: () => categories },
      dishes: { value: () => [dish] },
      createDish: vi.fn().mockResolvedValue(undefined),
      updateDish: vi.fn().mockResolvedValue(undefined),
      deleteDish: vi.fn().mockResolvedValue(undefined),
    };
    const dialogStub = { open: vi.fn().mockReturnValue({ afterClosed: () => of(dialogResult) }) };

    TestBed.configureTestingModule({
      providers: [
        { provide: MenuService, useValue: menuServiceStub },
        { provide: MatDialog, useValue: dialogStub },
      ],
    });
    const fixture = TestBed.createComponent(DishesTable);
    fixture.detectChanges();
    return { fixture, menuServiceStub, dialogStub };
  }

  it('lists existing dishes with their resolved category name', () => {
    const { fixture } = createFixture(undefined);
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="dish-row-name-dish-1"]').textContent).toContain('Soup');
    expect(el.querySelector('[data-testid="dish-row-category-dish-1"]').textContent).toContain('Starters');
  });

  it('creating via the dialog calls createDish', () => {
    const result: DishDialogResult = {
      menuCategoryId: 'cat-2',
      name: 'Burger',
      description: null,
      price: 9.99,
      isAvailable: true,
      imageUrl: null,
      weightGrams: 350,
    };
    const { fixture, menuServiceStub } = createFixture(result);

    fixture.nativeElement.querySelector('[data-testid="dish-add-button"]').click();

    expect(menuServiceStub.createDish).toHaveBeenCalledWith(result);
  });

  it('editing via the dialog, including a changed category, calls updateDish', () => {
    const result: DishDialogResult = {
      menuCategoryId: 'cat-2',
      name: 'Soup Deluxe',
      description: 'Rich broth',
      price: 5.5,
      isAvailable: true,
      imageUrl: 'https://example.com/soup2.jpg',
      weightGrams: 320,
    };
    const { fixture, menuServiceStub } = createFixture(result);

    fixture.nativeElement.querySelector('[data-testid="dish-edit-dish-1"]').click();

    expect(menuServiceStub.updateDish).toHaveBeenCalledWith('dish-1', {
      menuCategoryId: 'cat-2',
      name: 'Soup Deluxe',
      description: 'Rich broth',
      price: 5.5,
      isAvailable: true,
      imageUrl: 'https://example.com/soup2.jpg',
      weightGrams: 320,
    });
  });

  it('confirming delete calls deleteDish', () => {
    const { fixture, menuServiceStub } = createFixture(true);

    fixture.nativeElement.querySelector('[data-testid="dish-delete-dish-1"]').click();

    expect(menuServiceStub.deleteDish).toHaveBeenCalledWith('dish-1');
  });

  it('canceling delete does not call deleteDish', () => {
    const { fixture, menuServiceStub } = createFixture(false);

    fixture.nativeElement.querySelector('[data-testid="dish-delete-dish-1"]').click();

    expect(menuServiceStub.deleteDish).not.toHaveBeenCalled();
  });
});
