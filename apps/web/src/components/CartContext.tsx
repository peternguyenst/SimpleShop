import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import { useAuth } from "react-oidc-context";
import { api } from "../api/client";

interface CartState {
  count: number;
  refresh: () => Promise<void>;
}

const CartCtx = createContext<CartState>({
  count: 0,
  refresh: async () => {},
});

export function CartProvider({ children }: { children: React.ReactNode }) {
  const auth = useAuth();
  const [count, setCount] = useState(0);

  const refresh = useCallback(async () => {
    if (!auth.isAuthenticated) {
      setCount(0);
      return;
    }
    try {
      const basket = await api.baskets.getMine();
      setCount(basket.items.reduce((n, i) => n + i.quantity, 0));
    } catch {
      // ignore — badge is non-critical
    }
  }, [auth.isAuthenticated]);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const value = useMemo(() => ({ count, refresh }), [count, refresh]);
  return <CartCtx.Provider value={value}>{children}</CartCtx.Provider>;
}

export function useCart(): CartState {
  return useContext(CartCtx);
}
