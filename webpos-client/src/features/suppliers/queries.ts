import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { supplierApi } from '../../api/endpoints';
import type { Supplier } from '../../types/api';

export function useSuppliers(search?: string) {
  return useQuery({ queryKey: ['suppliers', search], queryFn: () => supplierApi.list({ search, pageSize: 100 }) });
}

export function useActiveSuppliers() {
  return useQuery({ queryKey: ['suppliers', 'active'], queryFn: supplierApi.active });
}

export function useSupplier(id?: number) {
  return useQuery({ queryKey: ['suppliers', id], queryFn: () => supplierApi.byId(id!), enabled: !!id });
}

export function useCreateSupplier() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: supplierApi.create,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['suppliers'] }),
  });
}

export function useUpdateSupplier() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, payload }: { id: number; payload: Omit<Supplier, 'id' | 'currentBalance'> }) => supplierApi.update(id, payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['suppliers'] }),
  });
}

export function useSupplierPayment() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ supplierId, payload }: { supplierId: number; payload: Parameters<typeof supplierApi.payment>[1] }) =>
      supplierApi.payment(supplierId, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['suppliers'] });
      queryClient.invalidateQueries({ queryKey: ['purchases'] });
    },
  });
}
