import { TestBed } from '@angular/core/testing';
import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { MatDialog } from '@angular/material/dialog';
import { MatButtonToggleHarness } from '@angular/material/button-toggle/testing';
import { MenuAdmin } from './menu-admin';
import { MenuService } from '../../menu.service';

describe('MenuAdmin', () => {
  function createFixture() {
    TestBed.configureTestingModule({
      providers: [
        {
          provide: MenuService,
          useValue: { categories: { value: () => [] }, dishes: { value: () => [] } },
        },
        { provide: MatDialog, useValue: { open: vi.fn() } },
      ],
    });
    const fixture = TestBed.createComponent(MenuAdmin);
    fixture.detectChanges();
    return fixture;
  }

  it('defaults to showing Categories', () => {
    const fixture = createFixture();
    const el = fixture.nativeElement;

    expect(el.querySelector('[data-testid="menu-admin-categories"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="menu-admin-dishes"]')).toBeNull();
  });

  it('switching to Dishes shows Dishes and hides Categories', async () => {
    const fixture = createFixture();
    const loader = TestbedHarnessEnvironment.loader(fixture);
    const dishesToggle = await loader.getHarness(
      MatButtonToggleHarness.with({ selector: '[data-testid="menu-admin-section-dishes"]' }),
    );
    await dishesToggle.check();
    fixture.detectChanges();

    const el = fixture.nativeElement;
    expect(el.querySelector('[data-testid="menu-admin-dishes"]')).toBeTruthy();
    expect(el.querySelector('[data-testid="menu-admin-categories"]')).toBeNull();
  });
});
