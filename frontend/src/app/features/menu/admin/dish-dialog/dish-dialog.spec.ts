import { TestBed } from '@angular/core/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatSelectHarness } from '@angular/material/select/testing';
import { DishDialog, DishDialogData } from './dish-dialog';
import { MenuCategory, MenuDish } from '../../menu.model';

describe('DishDialog', () => {
  const categories: MenuCategory[] = [
    { id: 'cat-1', name: 'Starters' },
    { id: 'cat-2', name: 'Mains' },
  ];

  function createFixture(dish: MenuDish | null) {
    const dialogRef = { close: vi.fn() };
    const data: DishDialogData = { dish, categories };
    TestBed.configureTestingModule({
      providers: [
        { provide: MAT_DIALOG_DATA, useValue: data },
        { provide: MatDialogRef, useValue: dialogRef },
      ],
    });
    const fixture = TestBed.createComponent(DishDialog);
    fixture.detectChanges();
    return { fixture, dialogRef };
  }

  const existingDish: MenuDish = {
    id: 'dish-1',
    menuCategoryId: 'cat-1',
    name: 'Soup',
    description: 'Hot soup',
    price: 4.5,
    isAvailable: false,
    imageUrl: 'https://example.com/soup.jpg',
    weightGrams: 300,
  };

  it('pre-fills values when editing an existing dish', () => {
    const { fixture } = createFixture(existingDish);
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="dish-dialog-name"]').value).toBe('Soup');
    expect(el.querySelector('[data-testid="dish-dialog-description"]').value).toBe('Hot soup');
    expect(el.querySelector('[data-testid="dish-dialog-price"]').value).toBe('4.5');
    expect(el.querySelector('[data-testid="dish-dialog-weight"]').value).toBe('300');
    expect(el.querySelector('[data-testid="dish-dialog-image-url"]').value).toBe(
      'https://example.com/soup.jpg',
    );
  });

  it('starts empty/default when creating a new dish', () => {
    const { fixture } = createFixture(null);
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="dish-dialog-name"]').value).toBe('');
    expect(el.querySelector('[data-testid="dish-dialog-price"]').value).toBe('0');
  });

  it('lists the given categories in the select', async () => {
    const { fixture } = createFixture(null);
    const loader = TestbedHarnessEnvironment.loader(fixture);
    const select = await loader.getHarness(MatSelectHarness);

    await select.open();
    const options = await select.getOptions();
    const labels = await Promise.all(options.map((o) => o.getText()));

    expect(labels).toEqual(['Starters', 'Mains']);
  });

  it('closes with the submitted values', async () => {
    const { fixture, dialogRef } = createFixture(null);
    const loader = TestbedHarnessEnvironment.loader(fixture);
    const select = await loader.getHarness(MatSelectHarness);
    await select.open();
    const options = await select.getOptions();
    await options[0].click();

    const el = fixture.nativeElement;
    el.querySelector('[data-testid="dish-dialog-name"]').value = 'Burger';
    el.querySelector('[data-testid="dish-dialog-name"]').dispatchEvent(new Event('input'));
    el.querySelector('[data-testid="dish-dialog-price"]').value = '9.99';
    el.querySelector('[data-testid="dish-dialog-price"]').dispatchEvent(new Event('input'));
    el.querySelector('[data-testid="dish-dialog-weight"]').value = '350';
    el.querySelector('[data-testid="dish-dialog-weight"]').dispatchEvent(new Event('input'));
    fixture.detectChanges();

    el.querySelector('form').dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(dialogRef.close).toHaveBeenCalledWith({
      menuCategoryId: 'cat-1',
      name: 'Burger',
      description: null,
      price: 9.99,
      isAvailable: true,
      imageUrl: null,
      weightGrams: 350,
    });
  });

  it('does not submit when a required field is empty', async () => {
    const { fixture, dialogRef } = createFixture(null);

    fixture.nativeElement.querySelector('form').dispatchEvent(new Event('submit'));
    await fixture.whenStable();

    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
