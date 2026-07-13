import { useQuery } from '@tanstack/react-query';
import { reportApi } from '../../api/endpoints';

export function useTodayReport() {
  return useQuery({ queryKey: ['reports', 'today'], queryFn: reportApi.today });
}

export function useTopProducts() {
  return useQuery({ queryKey: ['reports', 'top-products'], queryFn: reportApi.topProducts });
}

export function useLowStock() {
  return useQuery({ queryKey: ['reports', 'low-stock'], queryFn: reportApi.lowStock });
}

export function usePurchaseReport() {
  return useQuery({ queryKey: ['reports', 'purchases-summary'], queryFn: reportApi.purchasesSummary });
}

export function useCustomerReport() {
  return useQuery({ queryKey: ['reports', 'customers-summary'], queryFn: reportApi.customersSummary });
}
