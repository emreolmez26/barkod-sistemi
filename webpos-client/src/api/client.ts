import axios, { type AxiosResponse } from 'axios';
import type { ApiResponse } from '../types/api';

export const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? 'http://localhost:5014/api',
});

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('webpos.token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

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
