using WebPos.Domain.Enums;

namespace WebPos.Application.Common;

public static class MobilePermissions
{
    public const string CanUseMobileApp = nameof(CanUseMobileApp);
    public const string CanUseMobileScanner = nameof(CanUseMobileScanner);
    public const string CanUseMobileProductOnboarding = nameof(CanUseMobileProductOnboarding);
    public const string CanUseMobileStockCount = nameof(CanUseMobileStockCount);
    public const string CanUseMobilePurchaseReceiving = nameof(CanUseMobilePurchaseReceiving);
    public const string CanUseMobileWaste = nameof(CanUseMobileWaste);
    public const string CanUseMobileCustomerCollection = nameof(CanUseMobileCustomerCollection);
    public const string CanUseMobileDashboard = nameof(CanUseMobileDashboard);

    public static IReadOnlyList<string> All { get; } =
    [
        CanUseMobileApp,
        CanUseMobileScanner,
        CanUseMobileProductOnboarding,
        CanUseMobileStockCount,
        CanUseMobilePurchaseReceiving,
        CanUseMobileWaste,
        CanUseMobileCustomerCollection,
        CanUseMobileDashboard
    ];

    public static bool IsAllowed(UserRole role, string permission) => role switch
    {
        UserRole.Admin => All.Contains(permission),
        UserRole.Manager => All.Contains(permission),
        UserRole.Cashier => permission is CanUseMobileApp or CanUseMobileScanner or CanUseMobileCustomerCollection,
        _ => false
    };

    public static string RolesFor(string permission) => permission switch
    {
        CanUseMobileApp or CanUseMobileScanner or CanUseMobileCustomerCollection => "Admin,Manager,Cashier",
        _ => "Admin,Manager"
    };
}
