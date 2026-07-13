using Microsoft.Extensions.DependencyInjection;
using WebPos.Application.Services;

namespace WebPos.Application;

public static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CategoryService>();
        services.AddScoped<ProductService>();
        services.AddScoped<ProductBarcodeService>();
        services.AddScoped<BarcodeGenerationService>();
        services.AddScoped<AuditLogService>();
        services.AddScoped<CatalogProductService>();
        services.AddScoped<ProductImportService>();
        services.AddScoped<ProductOnboardingService>();
        services.AddScoped<SaleService>();
        services.AddScoped<RefundService>();
        services.AddScoped<CashSessionService>();
        services.AddScoped<HeldSaleService>();
        services.AddScoped<ReportService>();
        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<ProductCostService>();
        services.AddScoped<SupplierService>();
        services.AddScoped<PurchaseService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<StockCountService>();
        services.AddScoped<WasteService>();
        services.AddScoped<IdempotencyService>();
        return services;
    }
}
