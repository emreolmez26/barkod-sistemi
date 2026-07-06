import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { cashApi } from '../../api/endpoints';

export function useCashRegisters() {
  return useQuery({ queryKey: ['cash-registers'], queryFn: cashApi.registers });
}

export function useActiveCashSession() {
  return useQuery({ queryKey: ['cash-session', 'active'], queryFn: cashApi.active });
}

export function useOpenCashSession() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: cashApi.open,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['cash-session'] }),
  });
}

export function useCloseCashSession() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: cashApi.close,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['cash-session'] }),
  });
}

export function useCashMovement(type: 'in' | 'out') {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: type === 'in' ? cashApi.cashIn : cashApi.cashOut,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['cash-session'] }),
  });
}
