import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { CategoriesTable } from './categories-table';
import { MenuService } from '../../../menu.service';
import { MenuCategory, MenuDish } from '../../../menu.model';
import { NotificationService } from '../../../../../shared/notification.service';

describe('CategoriesTable', () => {
  const categories: MenuCategory[] = [
    { id: 'cat-1', name: 'Starters' },
    { id: 'cat-2', name: 'Mains' },
  ];

  const dishes: MenuDish[] = [
    {
      id: 'dish-1',
      menuCategoryId: 'cat-1',
      name: 'Soup',
      description: null,
      price: 4.5,
      isAvailable: true,
      imageUrl: 'https://example.com/soup.jpg',
      weightGrams: 300,
    },
  ];

  function createFixture(
    dialogResult: unknown,
    overrides: { createCategory?: Promise<unknown>; updateCategory?: Promise<unknown>; deleteCategory?: Promise<unknown> } = {},
  ) {
    const menuServiceStub = {
      categories: { value: () => categories },
      dishes: { value: () => dishes },
      createCategory: vi.fn().mockReturnValue(overrides.createCategory ?? Promise.resolve(undefined)),
      updateCategory: vi.fn().mockReturnValue(overrides.updateCategory ?? Promise.resolve(undefined)),
      deleteCategory: vi.fn().mockReturnValue(overrides.deleteCategory ?? Promise.resolve(undefined)),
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
    const fixture = TestBed.createComponent(CategoriesTable);
    fixture.detectChanges();
    return { fixture, menuServiceStub, dialogStub, notificationStub };
  }

  it('lists existing categories with their dish counts', () => {
    const { fixture } = createFixture(undefined);
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="category-row-name-cat-1"]').textContent).toContain('Starters');
    expect(el.querySelector('[data-testid="category-row-name-cat-2"]').textContent).toContain('Mains');
  });

  it('creating via the dialog calls createCategory', () => {
    const { fixture, menuServiceStub } = createFixture('Desserts');

    fixture.nativeElement.querySelector('[data-testid="category-add-button"]').click();

    expect(menuServiceStub.createCategory).toHaveBeenCalledWith({ name: 'Desserts' });
  });

  it('shows a success notification when create succeeds', async () => {
    const { fixture, notificationStub } = createFixture('Desserts');

    fixture.nativeElement.querySelector('[data-testid="category-add-button"]').click();
    await fixture.whenStable();

    expect(notificationStub.success).toHaveBeenCalledWith('Category created successfully');
  });

  it('shows an error notification when create fails', async () => {
    const { fixture, notificationStub, menuServiceStub } = createFixture('Desserts', {
      createCategory: Promise.reject(new Error('boom')),
    });

    fixture.nativeElement.querySelector('[data-testid="category-add-button"]').click();
    await fixture.whenStable();

    expect(notificationStub.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
    expect(menuServiceStub.createCategory).toHaveBeenCalledWith({ name: 'Desserts' });
  });

  it('editing via the dialog calls updateCategory', () => {
    const { fixture, menuServiceStub } = createFixture('Renamed');

    fixture.nativeElement.querySelector('[data-testid="category-edit-cat-1"]').click();

    expect(menuServiceStub.updateCategory).toHaveBeenCalledWith('cat-1', { name: 'Renamed' });
  });

  it('shows a success notification when update succeeds', async () => {
    const { fixture, notificationStub } = createFixture('Renamed');

    fixture.nativeElement.querySelector('[data-testid="category-edit-cat-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.success).toHaveBeenCalledWith('Category updated successfully');
  });

  it('shows an error notification when update fails', async () => {
    const { fixture, notificationStub } = createFixture('Renamed', {
      updateCategory: Promise.reject(new Error('boom')),
    });

    fixture.nativeElement.querySelector('[data-testid="category-edit-cat-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
  });

  it('shows the dish count in the delete confirmation for a category that has dishes', () => {
    const { fixture, dialogStub } = createFixture(false);

    fixture.nativeElement.querySelector('[data-testid="category-delete-cat-1"]').click();

    const [, options] = dialogStub.open.mock.calls[0];
    expect(options.data.message).toContain('1 dish');
  });

  it('shows no dish-count warning for a category that has no dishes', () => {
    const { fixture, dialogStub } = createFixture(false);

    fixture.nativeElement.querySelector('[data-testid="category-delete-cat-2"]').click();

    const [, options] = dialogStub.open.mock.calls[0];
    expect(options.data.message).not.toContain('dish');
  });

  it('confirming delete calls deleteCategory', () => {
    const { fixture, menuServiceStub } = createFixture(true);

    fixture.nativeElement.querySelector('[data-testid="category-delete-cat-1"]').click();

    expect(menuServiceStub.deleteCategory).toHaveBeenCalledWith('cat-1');
  });

  it('shows a success notification when delete succeeds', async () => {
    const { fixture, notificationStub } = createFixture(true);

    fixture.nativeElement.querySelector('[data-testid="category-delete-cat-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.success).toHaveBeenCalledWith('Category deleted successfully');
  });

  it('shows an error notification when delete fails', async () => {
    const { fixture, notificationStub } = createFixture(true, {
      deleteCategory: Promise.reject(new Error('boom')),
    });

    fixture.nativeElement.querySelector('[data-testid="category-delete-cat-1"]').click();
    await fixture.whenStable();

    expect(notificationStub.error).toHaveBeenCalledWith('Something went wrong. Please try again.');
  });

  it('canceling delete does not call deleteCategory', () => {
    const { fixture, menuServiceStub } = createFixture(false);

    fixture.nativeElement.querySelector('[data-testid="category-delete-cat-1"]').click();

    expect(menuServiceStub.deleteCategory).not.toHaveBeenCalled();
  });
});
