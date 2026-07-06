import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { categoryApi, productApi } from '../../api/endpoints';

export function useProducts(search?: string) {
  return useQuery({ queryKey: ['products', search], queryFn: () => productApi.list({ search, isActive: true, pageSize: 100 }) });
}

export function useCategories() {
  return useQuery({ queryKey: ['categories'], queryFn: categoryApi.list });
}

export function useCreateProduct() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: productApi.create,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['products'] }),
  });
}
