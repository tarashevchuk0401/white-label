import { Injectable } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { MenuCategory, MenuDish } from './menu.model';

/**
 * Fetches the tenant's full category and dish lists once (no `?categoryId=` query param) —
 * filtering by category happens client-side in menu-page, see design.md "Menu page: fetch
 * everything once, filter client-side". Both endpoints are anonymous on the backend; the global
 * auth interceptor still attaches the dev tenant header, which is all these calls need.
 */
@Injectable({ providedIn: 'root' })
export class MenuService {
  readonly categories = httpResource<MenuCategory[]>(
    () => `${environment.apiBaseUrl}/api/menu/categories`,
    { defaultValue: [] },
  );

  readonly dishes = httpResource<MenuDish[]>(() => `${environment.apiBaseUrl}/api/menu/dishes`, {
    defaultValue: [],
  });
}
