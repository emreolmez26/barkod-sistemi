import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { purchaseApi } from '../../api/endpoints';

export function usePurchases(search?: string) {
  return useQuery({ queryKey: ['purchases', search], queryFn: () => purchaseApi.list({ search, pageSize: 100 }) });
}

export function usePurchase(id?: number) {
  return useQuery({ queryKey: ['purchases', id], queryFn: () => purchaseApi.byId(id!), enabled: !!id });
}

export function useCreatePurchase() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: purchaseApi.create,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['purchases'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['suppliers'] });
    },
  });
}

export function usePurchasePayment() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ purchaseId, payload }: { purchaseId: number; payload: Parameters<typeof purchaseApi.payment>[1] }) =>
      purchaseApi.payment(purchaseId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['purchases'] });
      queryClient.invalidateQueries({ queryKey: ['suppliers'] });
    },
  });
}

export function usePurchaseReturn() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ purchaseId, payload }: { purchaseId: number; payload: Parameters<typeof purchaseApi.return>[1] }) =>
      purchaseApi.return(purchaseId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['purchases'] });
      queryClient.invalidateQueries({ queryKey: ['products'] });
      queryClient.invalidateQueries({ queryKey: ['suppliers'] });
    },
  });
}
