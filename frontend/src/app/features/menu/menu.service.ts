import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateMenuCategoryRequest,
  CreateMenuDishRequest,
  MenuCategory,
  MenuDish,
  UpdateMenuCategoryRequest,
  UpdateMenuDishRequest,
} from './menu.model';

/**
 * Fetches the tenant's full category and dish lists once (no `?categoryId=` query param) —
 * filtering by category happens client-side in menu-page, see design.md "Menu page: fetch
 * everything once, filter client-side". Both endpoints are anonymous on the backend; the global
 * auth interceptor still attaches the dev tenant header, which is all these calls need.
 *
 * The create/update/delete methods below are admin-only on the backend (the interceptor attaches
 * the bearer token for an authenticated admin same as any other call) — see
 * openspec/changes/add-admin-config-page/design.md "MenuService gains CRUD methods". Each reloads
 * the affected httpResource(s) afterward rather than patching local state optimistically.
 */
@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  readonly categories = httpResource<MenuCategory[]>(
    () => `${this.baseUrl}/api/menu/categories`,
    { defaultValue: [] },
  );

  readonly dishes = httpResource<MenuDish[]>(() => `${this.baseUrl}/api/menu/dishes`, {
    defaultValue: [],
  });

  async createCategory(request: CreateMenuCategoryRequest): Promise<MenuCategory> {
    const created = await firstValueFrom(
      this.http.post<MenuCategory>(`${this.baseUrl}/api/menu/categories`, request),
    );
    this.categories.reload();
    return created;
  }

  async updateCategory(id: string, request: UpdateMenuCategoryRequest): Promise<MenuCategory> {
    const updated = await firstValueFrom(
      this.http.put<MenuCategory>(`${this.baseUrl}/api/menu/categories/${id}`, request),
    );
    this.categories.reload();
    return updated;
  }

  /** Cascades to delete every dish in the category on the backend — reloads both resources. */
  async deleteCategory(id: string): Promise<void> {
    await firstValueFrom(this.http.delete(`${this.baseUrl}/api/menu/categories/${id}`));
    this.categories.reload();
    this.dishes.reload();
  }

  async createDish(request: CreateMenuDishRequest): Promise<MenuDish> {
    const created = await firstValueFrom(
      this.http.post<MenuDish>(`${this.baseUrl}/api/menu/dishes`, request),
    );
    this.dishes.reload();
    return created;
  }

  async updateDish(id: string, request: UpdateMenuDishRequest): Promise<MenuDish> {
    const updated = await firstValueFrom(
      this.http.put<MenuDish>(`${this.baseUrl}/api/menu/dishes/${id}`, request),
    );
    this.dishes.reload();
    return updated;
  }

  async deleteDish(id: string): Promise<void> {
    await firstValueFrom(this.http.delete(`${this.baseUrl}/api/menu/dishes/${id}`));
    this.dishes.reload();
  }
}
