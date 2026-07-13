import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { customerApi } from '../../api/endpoints';
import type { Customer } from '../../types/api';

export function useCustomers(search?: string) {
  return useQuery({ queryKey: ['customers', search], queryFn: () => customerApi.list({ search, pageSize: 100 }) });
}

export function useActiveCustomers(search?: string) {
  return useQuery({ queryKey: ['customers', 'active', search], queryFn: () => customerApi.active(search) });
}

export function useCustomer(id?: number) {
  return useQuery({ queryKey: ['customers', id], queryFn: () => customerApi.byId(id!), enabled: !!id });
}

export function useCreateCustomer() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: customerApi.create,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['customers'] }),
  });
}

export function useUpdateCustomer() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, payload }: { id: number; payload: Omit<Customer, 'id' | 'currentBalance' | 'availableLimit'> }) => customerApi.update(id, payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['customers'] }),
  });
}

export function useCustomerCollection() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ customerId, payload }: { customerId: number; payload: Parameters<typeof customerApi.collection>[1] }) =>
      customerApi.collection(customerId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['customers'] });
      queryClient.invalidateQueries({ queryKey: ['reports'] });
      queryClient.invalidateQueries({ queryKey: ['cash-session'] });
    },
  });
}
