# WebPos

WebPos, barkod okuyucu ile hızlı satış yapmaya uygun web tabanlı POS uygulamasıdır. Backend .NET 9 Web API ve EF Core ile katmanlı mimaride, frontend React + TypeScript + Vite ile geliştirilmiştir.

## Mimari

- `WebPos.Domain`: Entity ve enum modelleri.
- `WebPos.Application`: DTO, servis/use-case, validation ve soyutlamalar.
- `WebPos.Infrastructure`: EF Core `DbContext`, migration, SQLite persistence, seed data ve password hashing.
- `WebPos.Api`: Controller, middleware, JWT, Swagger ve DI konfigürasyonu.
- `WebPos.Tests`: İş kuralı ve SQLite integration testleri.
- `webpos-client`: React POS ve yönetim paneli.

## Teknolojiler

- .NET 9, ASP.NET Core Web API
- Entity Framework Core 9, SQLite
- FluentValidation
- JWT Authentication, role-based authorization
- Swagger / Swashbuckle
- React, TypeScript, Vite
- React Router, TanStack Query, Axios

## Backend Çalıştırma

```powershell
cd C:\Users\90546\Documents\Codex\WebPos
dotnet run --project WebPos.Api --launch-profile http
```

Swagger:

- `http://localhost:5014/swagger`
- HTTPS profili ile: `https://localhost:7206/swagger`

Development ortamında uygulama açılırken migration uygulanır ve seed data yüklenir.

## Frontend Çalıştırma

```powershell
cd C:\Users\90546\Documents\Codex\WebPos\webpos-client
npm install
npm run dev
```

Frontend adresi:

- `http://localhost:5173`

Varsayılan API adresi `http://localhost:5014/api` olarak ayarlıdır. HTTPS profiliyle çalışmak isterseniz `.env` dosyası oluşturup şunu yazabilirsiniz:

```env
VITE_API_URL=https://localhost:7206/api
```

## Migration

```powershell
dotnet ef migrations add MigrationName --project WebPos.Infrastructure --startup-project WebPos.Api --output-dir Persistence\Migrations
dotnet ef database update --project WebPos.Infrastructure --startup-project WebPos.Api
```

## Seed Kullanıcısı

- E-posta: `admin@webpos.local`
- Şifre: `Admin123!`
- Rol: `Admin`

Şifre veritabanında plain text değil, PBKDF2 hash olarak saklanır.

## Testler ve Build

```powershell
dotnet build WebPos.sln
dotnet test WebPos.sln
npm run build --prefix webpos-client
```

Kapsanan temel senaryolar:

- Tekrarlayan barkod engeli
- Negatif fiyat validasyonu
- Olmayan ürünün satılamaması
- Stoktan fazla satışın engellenmesi
- Satış sonrası stok düşümü
- Satış toplamının hesaplanması
- Aynı ProductId satırlarının gruplanması
- Hatalı satışta stok değişmemesi
- Günlük rapor toplamları

## Ana Endpointler

- `POST /api/auth/login`
- `GET /api/products`
- `GET /api/products/{id}`
- `GET /api/products/barcode/{barcode}`
- `POST /api/products`
- `PUT /api/products/{id}`
- `DELETE /api/products/{id}`
- `GET /api/categories`
- `POST /api/categories`
- `GET /api/sales`
- `GET /api/sales/{id}`
- `POST /api/sales`
- `GET /api/reports/today`
- `GET /api/reports/daily?date=`
- `GET /api/reports/date-range?startDate=&endDate=`
- `GET /api/reports/top-products`
- `GET /api/reports/low-stock`
- `GET /api/users`
- `POST /api/users`

## Proje Yapısı

```text
WebPos/
  WebPos.Api/
  WebPos.Application/
  WebPos.Domain/
  WebPos.Infrastructure/
  WebPos.Tests/
  webpos-client/
```

## Notlar

- Satış oluşturma akışı transaction içinde yürür.
- Ürün fiyatı satış isteğinden alınmaz, backend ürün kaydından okunur.
- Ürün silme soft delete olarak `IsActive = false` yapar.
- Swagger JWT Authorize desteği içerir.
