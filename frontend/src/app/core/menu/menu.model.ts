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

export interface CreateMenuCategoryRequest {
  name: string;
}

export interface UpdateMenuCategoryRequest {
  name: string;
}

/** `imageUrl` null/empty means "assign the default placeholder" — mirrors the backend's CreateMenuDishRequest. */
export interface CreateMenuDishRequest {
  menuCategoryId: string;
  name: string;
  description: string | null;
  price: number;
  isAvailable: boolean;
  imageUrl: string | null;
  weightGrams: number;
}

export interface UpdateMenuDishRequest {
  menuCategoryId: string;
  name: string;
  description: string | null;
  price: number;
  isAvailable: boolean;
  imageUrl: string;
  weightGrams: number;
}
