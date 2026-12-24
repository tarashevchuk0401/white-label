import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CartService } from '../cart/cart.service';
import { Order } from './order.model';

/**
 * `checkout()` posts to the real checkout endpoint, then reloads CartService's cart resource —
 * the one coupling between the two services (design.md Decision 7). `orders` exposes the
 * caller's order history for the Profile page's History of orders tab.
 */
@Injectable({ providedIn: 'root' })
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;
  private readonly cartService = inject(CartService);

  readonly orders = httpResource<Order[]>(() => `${this.baseUrl}/api/orders/me`, {
    defaultValue: [],
  });

  async checkout(): Promise<Order> {
    const order = await firstValueFrom(this.http.post<Order>(`${this.baseUrl}/api/orders`, {}));
    this.cartService.items.reload();
    return order;
  }
}
