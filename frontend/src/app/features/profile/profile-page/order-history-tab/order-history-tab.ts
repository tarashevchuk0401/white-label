import { Component, inject } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { OrderService } from '../../../../core/orders/order.service';

/**
 * Real order history, replacing the placeholder — see design.md. Styled entirely with Material
 * system tokens (`--mat-sys-*`) and this app's own `--space-unit`, never a hardcoded color, so it
 * follows whatever a tenant's theme currently is (see TenantThemeService) with no extra wiring.
 * No pagination — a tenant's order volume is small enough for this starter not to need it yet.
 */
@Component({
  selector: 'app-order-history-tab',
  imports: [CurrencyPipe, DatePipe, MatCardModule],
  templateUrl: './order-history-tab.html',
  styleUrl: './order-history-tab.scss',
})
export class OrderHistoryTab {
  protected readonly orderService = inject(OrderService);
}
