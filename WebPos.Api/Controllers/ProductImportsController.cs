using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Policy = BarcodePermissions.CanImportProductBarcodes)]
[Route("api/product-imports")]
public sealed class ProductImportsController(ProductImportService productImportService, IdempotencyService idempotencyService) : ControllerBase
{
    [HttpGet("template")]
    public ActionResult Template()
    {
        var headers = productImportService.TemplateColumns().Select(x => x.TurkishHeader);
        var sample = new[] { "ORNEK-1", "8690000000011", "", "", "8690000001018", "24", "", "Örnek Ürün", "Örnek Marka", "İçecek", "10.50", "20.00", "12", "3", "Adet", "true" };
        var csv = string.Join(Environment.NewLine, [string.Join(",", headers), string.Join(",", sample)]);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv", "webpos-urun-import-sablonu.csv");
    }

    [HttpPost("finalize")]
    public async Task<ActionResult<ApiResponse<ProductImportJobDto>>> Finalize(FinalizeProductImportRequest request, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
    {
        var key = idempotencyKey ?? request.ImportKey;
        var result = await idempotencyService.ExecuteAsync("ProductImport.Finalize", key, () => productImportService.FinalizeAsync(request, cancellationToken), x => x.Id, cancellationToken);
        return Ok(ApiResponse<ProductImportJobDto>.Ok(result, "Ürün import tamamlandı."));
    }

    [HttpGet("export")]
    public async Task<ActionResult> Export([FromQuery] ProductQuery query, CancellationToken cancellationToken)
    {
        var csv = await productImportService.ExportCsvAsync(query, cancellationToken);
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray(), "text/csv", "webpos-urunler.csv");
    }
}
