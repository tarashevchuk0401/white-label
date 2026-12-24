import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../auth/auth.service';
import { AddCartItemRequest, CartItem, UpdateCartItemRequest } from './cart.model';

/**
 * Fetches the caller's own cart via `httpResource`. Each mutation calls its endpoint and then
 * `.reload()`s the cart resource — the same "mutate, then reload" shape `MenuService`'s admin
 * methods already use (see design.md Decision 7). Unlike ProfileService's `.set()` approach, a
 * cart mutation's response is only the one changed/removed item, not the full list, so reloading
 * is simpler than hand-merging it.
 *
 * The fetch is gated on `AuthService.isAuthenticated()` (returning `undefined` from the URL
 * factory skips it) so this service is safe to inject anywhere — including the app-wide toolbar,
 * which renders on every page, signed in or not — without firing a doomed 401 request for a
 * signed-out visitor.
 */
@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly http = inject(HttpClient);
  private readonly authService = inject(AuthService);
  private readonly baseUrl = environment.apiBaseUrl;

  readonly items = httpResource<CartItem[]>(
    () => (this.authService.isAuthenticated() ? `${this.baseUrl}/api/cart/items` : undefined),
    { defaultValue: [] },
  );

  async addItem(request: AddCartItemRequest): Promise<CartItem> {
    const created = await firstValueFrom(
      this.http.post<CartItem>(`${this.baseUrl}/api/cart/items`, request),
    );
    this.items.reload();
    return created;
  }

  async updateQuantity(itemId: string, request: UpdateCartItemRequest): Promise<CartItem> {
    const updated = await firstValueFrom(
      this.http.put<CartItem>(`${this.baseUrl}/api/cart/items/${itemId}`, request),
    );
    this.items.reload();
    return updated;
  }

  async removeItem(itemId: string): Promise<void> {
    await firstValueFrom(this.http.delete(`${this.baseUrl}/api/cart/items/${itemId}`));
    this.items.reload();
  }
}
