import axios, { type AxiosResponse } from 'axios';
import type { ApiResponse } from '../types/api';
import { clearSession, getStoredToken } from '../features/auth/authStore';

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? '/api',
});

let redirectingToLogin = false;

api.interceptors.request.use((config) => {
  const token = getStoredToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

api.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (!redirectingToLogin && axios.isAxiosError(error) && error.response?.status === 401 && !String(error.config?.url ?? '').includes('/auth/login')) {
      redirectingToLogin = true;
      clearSession();
      const returnUrl = `${window.location.pathname}${window.location.search}`;
      window.location.replace(`/login?reason=session-expired&returnUrl=${encodeURIComponent(returnUrl)}`);
    }
    return Promise.reject(error);
  },
);

export async function unwrap<T>(promise: Promise<AxiosResponse<ApiResponse<T>>>): Promise<T> {
  const response = await promise;
  return response.data.data;
}

export function getApiErrorMessage(error: unknown, fallback: string): string {
  if (axios.isAxiosError<ApiResponse<unknown>>(error)) {
    const message = error.response?.data?.message;
    if (message) {
      return message;
    }

    const validationError = error.response?.data?.errors?.[0];
    if (validationError) {
      return validationError;
    }
  }

  return fallback;
}
