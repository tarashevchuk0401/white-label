// Mirrors the backend's MenuCategoryResponse/MenuDishResponse exactly
// (backend/src/Modules/Menu/Contracts.cs).

export interface MenuCategory {
  id: string;
  name: string;
}

export interface MenuDish {
  id: string;
  menuCategoryId: string;
  name: string;
  description: string | null;
  price: number;
  isAvailable: boolean;
  imageUrl: string;
  weightGrams: number;
}
