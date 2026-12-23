import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of } from 'rxjs';
import { CategoriesTable } from './categories-table';
import { MenuService } from '../../menu.service';
import { MenuCategory, MenuDish } from '../../menu.model';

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

  function createFixture(dialogResult: unknown) {
    const menuServiceStub = {
      categories: { value: () => categories },
      dishes: { value: () => dishes },
      createCategory: vi.fn().mockResolvedValue(undefined),
      updateCategory: vi.fn().mockResolvedValue(undefined),
      deleteCategory: vi.fn().mockResolvedValue(undefined),
    };
    const dialogStub = { open: vi.fn().mockReturnValue({ afterClosed: () => of(dialogResult) }) };

    TestBed.configureTestingModule({
      providers: [
        { provide: MenuService, useValue: menuServiceStub },
        { provide: MatDialog, useValue: dialogStub },
      ],
    });
    const fixture = TestBed.createComponent(CategoriesTable);
    fixture.detectChanges();
    return { fixture, menuServiceStub, dialogStub };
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

  it('editing via the dialog calls updateCategory', () => {
    const { fixture, menuServiceStub } = createFixture('Renamed');

    fixture.nativeElement.querySelector('[data-testid="category-edit-cat-1"]').click();

    expect(menuServiceStub.updateCategory).toHaveBeenCalledWith('cat-1', { name: 'Renamed' });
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

  it('canceling delete does not call deleteCategory', () => {
    const { fixture, menuServiceStub } = createFixture(false);

    fixture.nativeElement.querySelector('[data-testid="category-delete-cat-1"]').click();

    expect(menuServiceStub.deleteCategory).not.toHaveBeenCalled();
  });
});
