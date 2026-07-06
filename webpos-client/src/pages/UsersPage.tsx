import { type FormEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { userApi } from '../api/endpoints';
import type { UserRole } from '../types/api';

export function UsersPage() {
  const users = useQuery({ queryKey: ['users'], queryFn: userApi.list });
  const queryClient = useQueryClient();
  const create = useMutation({ mutationFn: userApi.create, onSuccess: () => queryClient.invalidateQueries({ queryKey: ['users'] }) });

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    await create.mutateAsync({
      fullName: String(form.get('fullName')),
      email: String(form.get('email')),
      password: String(form.get('password')),
      role: String(form.get('role')) as UserRole,
    });
    event.currentTarget.reset();
  }

  return (
    <section className="page-stack">
      <h1>Kullanıcılar</h1>
      <form className="inline-form compact" onSubmit={submit}>
        <input name="fullName" placeholder="Ad soyad" required />
        <input name="email" type="email" placeholder="E-posta" required />
        <input name="password" type="password" placeholder="Şifre" required />
        <select name="role" defaultValue="Cashier">
          <option value="Admin">Admin</option>
          <option value="Manager">Manager</option>
          <option value="Cashier">Cashier</option>
        </select>
        <button className="primary-button" type="submit">Ekle</button>
      </form>
      <div className="data-table">
        {users.data?.map((user) => <div className="data-row user-cols" key={user.id}><strong>{user.fullName}</strong><span>{user.email}</span><span>{user.role}</span><span>{user.isActive ? 'Aktif' : 'Pasif'}</span></div>)}
      </div>
    </section>
  );
}
