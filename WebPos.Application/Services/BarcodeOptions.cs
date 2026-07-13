namespace WebPos.Application.Services;

public sealed class BarcodeOptions
{
    public string InternalPrefix { get; set; } = "290";
    public string ScannerSubmitKey { get; set; } = "Enter";
    public bool FocusAfterScan { get; set; } = true;
    public bool UnknownBarcodeQuickCreate { get; set; } = true;
    public bool LabelPriceVisible { get; set; } = true;
    public bool ConfirmPackageBarcode { get; set; }
}
