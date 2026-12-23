import { Component, signal } from '@angular/core';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { CategoriesTable } from './categories-table/categories-table';
import { DishesTable } from './dishes-table/dishes-table';

type MenuAdminSection = 'categories' | 'dishes';

/**
 * Sub-navigation inside the admin configuration page's Menu tab — a button-toggle, not nested
 * tabs, per design.md "Sub-navigation inside the Menu tab".
 */
@Component({
  selector: 'app-menu-admin',
  imports: [MatButtonToggleModule, CategoriesTable, DishesTable],
  templateUrl: './menu-admin.html',
  styleUrl: './menu-admin.scss',
})
export class MenuAdmin {
  protected readonly activeSection = signal<MenuAdminSection>('categories');

  protected selectSection(section: MenuAdminSection): void {
    this.activeSection.set(section);
  }
}
