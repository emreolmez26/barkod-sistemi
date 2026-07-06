import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { heldSaleApi } from '../../api/endpoints';

export function useHeldSales() {
  return useQuery({ queryKey: ['held-sales'], queryFn: heldSaleApi.list });
}

export function useHoldSale() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: heldSaleApi.hold,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['held-sales'] }),
  });
}

export function useRecallHeldSale() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: heldSaleApi.recall,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['held-sales'] }),
  });
}
