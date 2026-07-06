import { type FormEvent } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { categoryApi } from '../api/endpoints';
import { useCategories } from '../features/products/queries';

export function CategoriesPage() {
  const categories = useCategories();
  const queryClient = useQueryClient();
  const create = useMutation({ mutationFn: categoryApi.create, onSuccess: () => queryClient.invalidateQueries({ queryKey: ['categories'] }) });

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    await create.mutateAsync(String(form.get('name')));
    event.currentTarget.reset();
  }

  return (
    <section className="page-stack">
      <h1>Kategoriler</h1>
      <form className="inline-form compact" onSubmit={submit}>
        <input name="name" placeholder="Kategori adı" required />
        <button className="primary-button" type="submit">Ekle</button>
      </form>
      <div className="data-table">
        {categories.data?.map((category) => <div className="data-row two-cols" key={category.id}><strong>{category.name}</strong><span>{category.isActive ? 'Aktif' : 'Pasif'}</span></div>)}
      </div>
    </section>
  );
}
