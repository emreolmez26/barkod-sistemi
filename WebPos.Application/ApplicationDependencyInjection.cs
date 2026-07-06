using Microsoft.Extensions.DependencyInjection;
using WebPos.Application.Services;

namespace WebPos.Application;

public static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<CategoryService>();
        services.AddScoped<ProductService>();
        services.AddScoped<SaleService>();
        services.AddScoped<RefundService>();
        services.AddScoped<CashSessionService>();
        services.AddScoped<HeldSaleService>();
        services.AddScoped<ReportService>();
        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        return services;
    }
}
