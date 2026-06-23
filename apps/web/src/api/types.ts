// Wire contracts mirrored from docs/api-contract.md (camelCase JSON).

export interface ProductResponse {
  id: string;
  name: string;
  description: string;
  category: string;
  price: number;
  currency: string;
  sizes: string[];
}

export interface CreateProductRequest {
  name: string;
  description: string;
  category: string;
  price: number;
  currency: string;
  sizes: string[];
}

export interface BasketItem {
  productId: string;
  productName: string;
  size: string;
  unitPrice: number;
  currency: string;
  quantity: number;
  lineTotal: number;
}

export interface BasketResponse {
  userId: string;
  items: BasketItem[];
  total: number;
}

export interface AddItemRequest {
  productId: string;
  size: string;
  quantity: number;
}

export interface OrderLine {
  productId: string;
  productName: string;
  size: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
}

export type OrderStatus = "Placed" | "Cancelled";

export interface OrderResponse {
  id: string;
  userId: string;
  status: OrderStatus;
  placedAt: string;
  lines: OrderLine[];
  total: number;
}

export interface InventoryStock {
  size: string;
  available: number;
}

export interface InventoryResponse {
  productId: string;
  stocks: InventoryStock[];
}

export interface AdjustStockRequest {
  size: string;
  delta: number;
}

export interface ProductQuery {
  category?: string;
  page?: number;
  pageSize?: number;
}
