import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { DishesTable } from './dishes-table';
import { MenuService } from '../../../menu.service';
import { MenuCategory, MenuDish } from '../../../menu.model';
import { DishDialogResult } from '../../dish-dialog/dish-dialog';
import { NotificationService } from '../../../../../shared/notification.service';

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

  function createFixture(
    dialogResult: unknown,
    overrides: { createDish?: Promise<unknown>; updateDish?: Promise<unknown>; deleteDish?: Promise<unknown> } = {},
  ) {
    const menuServiceStub = {
      categories: { value: () => categories },
      dishes: { value: () => [dish] },
      createDish: vi.fn().mockReturnValue(overrides.createDish ?? Promise.resolve(undefined)),
      updateDish: vi.fn().mockReturnValue(overrides.updateDish ?? Promise.resolve(undefined)),
      deleteDish: vi.fn().mockReturnValue(overrides.deleteDish ?? Promise.resolve(undefined)),
    };
    const dialogStub = { open: vi.fn().mockReturnValue({ afterClosed: () => of(dialogResult) }) };
    const notificationStub = { success: vi.fn(), error: vi.fn() };

    TestBed.configureTestingModule({
      providers: [
        { provide: MenuService, useValue: menuServiceStub },
        { provide: MatDialog, useValue: dialogStub },
        { provide: NotificationService, useValue: notificationStub },
      ],
    });
    const fixture = TestBed.createComponent(DishesTable);
    fixture.detectChanges();
    return { fixture, menuServiceStub, dialogStub, notificationStub };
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

  it('shows a success notification when create succeeds', async () => {
    const result: DishDialogResult = {
      menuCategoryId: 'cat-2',
      name: 'Burger',
      description: null,
      price: 9.99,
      isAvailable: true,
      imageUrl: null,
      weightGrams: 350,
    };
    const { fixture, notificationStub } = createFixture(result);

    fixture.nativeElement.querySelector('[data-testid="dish-add-button"]').click();
    await fixture.whenStable();

    expect(notificationStub.success).toHaveBeenCalledWith('Dish created successfully');
  });

  it('shows an error notification when create fails', async () => {
    const result: DishDialogResult = {
      menuCategoryId: 'cat-2',
      name: 'Burger',
      description: null,
      price: 9.99,
      isAvailable: true,
      imageUrl: null,
      weightGrams: 350,
    };
    const { fixture, notificationStub } = createFixture(result, {
      createDish: Promise.reject(new Error('boom')),
    });

    fixture.nativeElement.querySelector('[data-testid="dish-add-button"]').click();
    await fixture.whenStable();

    expect(notificationStub.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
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

  it('shows a success notification when update succeeds', async () => {
    const result: DishDialogResult = {
      menuCategoryId: 'cat-2',
      name: 'Soup Deluxe',
      description: 'Rich broth',
      price: 5.5,
      isAvailable: true,
      imageUrl: 'https://example.com/soup2.jpg',
      weightGrams: 320,
    };
    const { fixture, notificationStub } = createFixture(result);

    fixture.nativeElement.querySelector('[data-testid="dish-edit-dish-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.success).toHaveBeenCalledWith('Dish updated successfully');
  });

  it('shows an error notification when update fails', async () => {
    const result: DishDialogResult = {
      menuCategoryId: 'cat-2',
      name: 'Soup Deluxe',
      description: 'Rich broth',
      price: 5.5,
      isAvailable: true,
      imageUrl: 'https://example.com/soup2.jpg',
      weightGrams: 320,
    };
    const { fixture, notificationStub } = createFixture(result, {
      updateDish: Promise.reject(new Error('boom')),
    });

    fixture.nativeElement.querySelector('[data-testid="dish-edit-dish-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
  });

  it('confirming delete calls deleteDish', () => {
    const { fixture, menuServiceStub } = createFixture(true);

    fixture.nativeElement.querySelector('[data-testid="dish-delete-dish-1"]').click();

    expect(menuServiceStub.deleteDish).toHaveBeenCalledWith('dish-1');
  });

  it('shows a success notification when delete succeeds', async () => {
    const { fixture, notificationStub } = createFixture(true);

    fixture.nativeElement.querySelector('[data-testid="dish-delete-dish-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.success).toHaveBeenCalledWith('Dish deleted successfully');
  });

  it('shows an error notification when delete fails', async () => {
    const { fixture, notificationStub } = createFixture(true, {
      deleteDish: Promise.reject(new Error('boom')),
    });

    fixture.nativeElement.querySelector('[data-testid="dish-delete-dish-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
  });

  it('canceling delete does not call deleteDish', () => {
    const { fixture, menuServiceStub } = createFixture(false);

    fixture.nativeElement.querySelector('[data-testid="dish-delete-dish-1"]').click();

    expect(menuServiceStub.deleteDish).not.toHaveBeenCalled();
  });
});
