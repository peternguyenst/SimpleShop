import axios, {
  AxiosError,
  type AxiosRequestConfig,
  type InternalAxiosRequestConfig,
} from "axios";
import { getAccessToken } from "../auth/authToken";
import { forceLogout, trySilentRenew } from "./authBridge";

const baseURL = (import.meta.env.VITE_API_BASE_URL ?? "").replace(/\/$/, "");

/** The single shared axios instance every API call goes through. */
export const http = axios.create({
  baseURL,
  headers: { "Content-Type": "application/json" },
});

// --- Request interceptor: attach the current OIDC access token. ---
http.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const token = getAccessToken();
  if (token) {
    config.headers.set("Authorization", `Bearer ${token}`);
  }
  return config;
});

// --- Response interceptor: on a 401, attempt one silent renew + retry. ---
interface RetriableConfig extends AxiosRequestConfig {
  _retried?: boolean;
}

http.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const original = error.config as RetriableConfig | undefined;
    const status = error.response?.status;

    if (status === 401 && original && !original._retried) {
      original._retried = true;
      const newToken = await trySilentRenew();
      if (newToken) {
        original.headers = {
          ...(original.headers ?? {}),
          Authorization: `Bearer ${newToken}`,
        };
        return http(original);
      }
      // Renew failed -> both tokens are dead. Sign the user out.
      await forceLogout();
    }

    return Promise.reject(error);
  },
);
