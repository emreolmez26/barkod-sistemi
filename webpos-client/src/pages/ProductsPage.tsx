import { useState, type FormEvent } from 'react';
import { useCategories, useCreateProduct, useProducts } from '../features/products/queries';
import { money } from '../utils/money';

export function ProductsPage() {
  const [search, setSearch] = useState('');
  const products = useProducts(search);
  const categories = useCategories();
  const createProduct = useCreateProduct();

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    await createProduct.mutateAsync({
      name: String(form.get('name')),
      barcode: String(form.get('barcode')),
      purchasePrice: Number(form.get('purchasePrice')),
      salePrice: Number(form.get('salePrice')),
      stockQuantity: Number(form.get('stockQuantity')),
      minimumStockQuantity: Number(form.get('minimumStockQuantity')),
      categoryId: Number(form.get('categoryId')),
    });
    event.currentTarget.reset();
  }

  return (
    <section className="page-stack">
      <h1>Ürünler</h1>
      <form className="inline-form" onSubmit={submit}>
        <input name="name" placeholder="Ürün adı" required />
        <input name="barcode" placeholder="Barkod" required />
        <input name="purchasePrice" type="number" min="0" step="0.01" placeholder="Alış" required />
        <input name="salePrice" type="number" min="0.01" step="0.01" placeholder="Satış" required />
        <input name="stockQuantity" type="number" min="0" step="0.001" placeholder="Stok" required />
        <input name="minimumStockQuantity" type="number" min="0" step="0.001" placeholder="Min stok" required />
        <select name="categoryId" required>
          <option value="">Kategori</option>
          {categories.data?.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}
        </select>
        <button className="primary-button" type="submit">Ekle</button>
      </form>
      <input className="search-input" value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Ürün veya barkod ara" />
      <div className="data-table">
        <div className="data-head product-cols"><span>Ürün</span><span>Barkod</span><span>Kategori</span><span>Stok</span><span>Fiyat</span></div>
        {products.data?.items.map((product) => (
          <div className="data-row product-cols" key={product.id}>
            <strong>{product.name}</strong>
            <span>{product.barcode}</span>
            <span>{product.categoryName}</span>
            <span>{product.stockQuantity}</span>
            <span>{money(product.salePrice)}</span>
          </div>
        ))}
      </div>
    </section>
  );
}
