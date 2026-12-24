// Mirrors the backend's OrderItemResponse/OrderResponse exactly
// (backend/src/Modules/Ordering/Contracts.cs).

export interface OrderItem {
  menuDishId: string;
  menuDishName: string;
  unitPrice: number;
  quantity: number;
}

export interface Order {
  id: string;
  status: string;
  placedAt: string;
  items: OrderItem[];
  total: number;
}
