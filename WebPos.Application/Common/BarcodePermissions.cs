using WebPos.Domain.Enums;

namespace WebPos.Application.Common;

public static class BarcodePermissions
{
    public const string CanManageProductBarcodes = nameof(CanManageProductBarcodes);
    public const string CanGenerateInternalBarcode = nameof(CanGenerateInternalBarcode);
    public const string CanPrintBarcodeLabels = nameof(CanPrintBarcodeLabels);
    public const string CanCreateProductFromUnknownBarcode = nameof(CanCreateProductFromUnknownBarcode);
    public const string CanImportProductBarcodes = nameof(CanImportProductBarcodes);
    public const string CanManageBarcodeSettings = nameof(CanManageBarcodeSettings);

    public static IReadOnlyList<string> All { get; } =
    [
        CanManageProductBarcodes,
        CanGenerateInternalBarcode,
        CanPrintBarcodeLabels,
        CanCreateProductFromUnknownBarcode,
        CanImportProductBarcodes,
        CanManageBarcodeSettings
    ];

    public static bool IsAllowed(UserRole role, string permission) => role switch
    {
        UserRole.Admin => All.Contains(permission),
        UserRole.Manager => permission != CanManageBarcodeSettings,
        _ => false
    };

    public static string RolesFor(string permission) => permission == CanManageBarcodeSettings ? "Admin" : "Admin,Manager";
}
