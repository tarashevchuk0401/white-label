// Mirrors the backend's CartItemResponse/AddCartItemRequest/UpdateCartItemRequest exactly
// (backend/src/Modules/Ordering/Contracts.cs).

export interface CartItem {
  id: string;
  menuDishId: string;
  menuDishName: string;
  unitPrice: number;
  quantity: number;
}

export interface AddCartItemRequest {
  menuDishId: string;
}

export interface UpdateCartItemRequest {
  quantity: number;
}
