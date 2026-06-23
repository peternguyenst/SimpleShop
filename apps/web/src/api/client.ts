import { http } from "./http";
import type {
  AddItemRequest,
  AdjustStockRequest,
  BasketResponse,
  InventoryResponse,
  OrderResponse,
  ProductQuery,
  ProductResponse,
} from "./types";

// --- catalog-service ---
export const products = {
  async list(query: ProductQuery = {}): Promise<ProductResponse[]> {
    const { data } = await http.get<ProductResponse[]>("/products", {
      params: {
        category: query.category || undefined,
        page: query.page,
        pageSize: query.pageSize,
      },
    });
    return data;
  },
  async get(id: string): Promise<ProductResponse> {
    const { data } = await http.get<ProductResponse>(`/products/${id}`);
    return data;
  },
};

// --- basket-service (always /me) ---
export const baskets = {
  async getMine(): Promise<BasketResponse> {
    const { data } = await http.get<BasketResponse>("/baskets/me");
    return data;
  },
  async addItem(item: AddItemRequest): Promise<BasketResponse> {
    const { data } = await http.put<BasketResponse>("/baskets/me/items", item);
    return data;
  },
  async removeItem(productId: string, size: string): Promise<BasketResponse> {
    const { data } = await http.delete<BasketResponse>(
      `/baskets/me/items/${productId}`,
      { params: { size } },
    );
    return data;
  },
  async clear(): Promise<void> {
    await http.delete("/baskets/me");
  },
};

// --- ordering-service ---
export const orders = {
  async place(): Promise<OrderResponse> {
    // Checkout takes no body — the user is the token sub, basket fetched server-side.
    // ordering requires an Idempotency-Key (replay-safe checkout); one per attempt.
    const { data } = await http.post<OrderResponse>(
      "/orders",
      {},
      { headers: { "Idempotency-Key": crypto.randomUUID() } },
    );
    return data;
  },
  async get(id: string): Promise<OrderResponse> {
    const { data } = await http.get<OrderResponse>(`/orders/${id}`);
    return data;
  },
  async listMine(): Promise<OrderResponse[]> {
    const { data } = await http.get<OrderResponse[]>("/orders");
    return data;
  },
};

// --- inventory-service ---
export const inventory = {
  async get(productId: string): Promise<InventoryResponse> {
    const { data } = await http.get<InventoryResponse>(
      `/inventory/${productId}`,
    );
    return data;
  },
  async getMany(productIds: string[]): Promise<InventoryResponse[]> {
    const { data } = await http.get<InventoryResponse[]>("/inventory", {
      params: { productIds: productIds.join(",") },
    });
    return data;
  },
  async adjust(
    productId: string,
    body: AdjustStockRequest,
  ): Promise<InventoryResponse> {
    const { data } = await http.post<InventoryResponse>(
      `/inventory/${productId}/adjust`,
      body,
    );
    return data;
  },
};

export const api = { products, baskets, orders, inventory };
