using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager,Cashier")]
[Route("api/[controller]")]
public sealed class ProductsController(ProductService productService, ProductBarcodeService productBarcodeService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductDto>>>> Get([FromQuery] ProductQuery query, CancellationToken cancellationToken)
    {
        var result = await productService.GetAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductDto>>.Ok(result));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await productService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(result));
    }

    [HttpGet("barcode/{barcode}")]
    [Authorize(Policy = MobilePermissions.CanUseMobileScanner)]
    public async Task<ActionResult<ApiResponse<BarcodeLookupDto>>> GetByBarcode(string barcode, CancellationToken cancellationToken)
    {
        var result = await productService.GetByBarcodeAsync(barcode, cancellationToken);
        return Ok(ApiResponse<BarcodeLookupDto>.Ok(result));
    }

    [HttpGet("mobile/barcode/{barcode}")]
    [Authorize(Policy = MobilePermissions.CanUseMobileScanner)]
    public async Task<ActionResult<ApiResponse<MobileProductLookupDto>>> GetMobileByBarcode(string barcode, CancellationToken cancellationToken)
    {
        var result = await productService.GetByBarcodeAsync(barcode, cancellationToken);
        decimal? purchasePrice = User.IsInRole("Admin") || User.IsInRole("Manager") ? result.PurchasePrice : null;
        var mobile = new MobileProductLookupDto(result.ProductId, result.ProductName, result.Barcode, result.BarcodeType,
            result.UnitMultiplier, result.IsPrimary, result.SalePrice, purchasePrice, result.StockQuantity,
            result.MinimumStockQuantity, result.CategoryName, result.IsActive, result.Brand, result.Unit);
        return Ok(ApiResponse<MobileProductLookupDto>.Ok(mobile));
    }

    [HttpGet("generate-barcode")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<object>>> GenerateBarcode(CancellationToken cancellationToken)
    {
        var barcode = await productService.GenerateInternalBarcodeAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { barcode }));
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var result = await productService.CreateAsync(request, cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(result));
    }

    [HttpPost("quick-create-from-barcode")]
    [Authorize(Policy = BarcodePermissions.CanCreateProductFromUnknownBarcode)]
    public async Task<ActionResult<ApiResponse<ProductDto>>> QuickCreate(QuickCreateProductFromBarcodeRequest request, CancellationToken cancellationToken)
    {
        var result = await productService.QuickCreateFromBarcodeAsync(request, cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(result, "Ürün ve primary barkodu oluşturuldu."));
    }

    [HttpGet("{id:int}/barcodes")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductBarcodeDto>>>> GetBarcodes(int id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<ProductBarcodeDto>>.Ok(await productBarcodeService.GetAsync(id, cancellationToken)));
    }

    [HttpPost("{id:int}/barcodes")]
    [Authorize(Policy = BarcodePermissions.CanManageProductBarcodes)]
    public async Task<ActionResult<ApiResponse<ProductBarcodeDto>>> AddBarcode(int id, CreateProductBarcodeRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<ProductBarcodeDto>.Ok(await productBarcodeService.AddAsync(id, request, cancellationToken), "Barkod eklendi."));
    }

    [HttpPut("{id:int}/barcodes/{barcodeId:int}")]
    [Authorize(Policy = BarcodePermissions.CanManageProductBarcodes)]
    public async Task<ActionResult<ApiResponse<ProductBarcodeDto>>> UpdateBarcode(int id, int barcodeId, UpdateProductBarcodeRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<ProductBarcodeDto>.Ok(await productBarcodeService.UpdateAsync(id, barcodeId, request, cancellationToken), "Barkod güncellendi."));
    }

    [HttpPatch("{id:int}/barcodes/{barcodeId:int}/deactivate")]
    [Authorize(Policy = BarcodePermissions.CanManageProductBarcodes)]
    public async Task<ActionResult<ApiResponse<object>>> DeactivateBarcode(int id, int barcodeId, CancellationToken cancellationToken)
    {
        await productBarcodeService.DeactivateAsync(id, barcodeId, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { id = barcodeId }, "Barkod pasife alındı."));
    }

    [HttpPatch("{id:int}/barcodes/{barcodeId:int}/set-primary")]
    [Authorize(Policy = BarcodePermissions.CanManageProductBarcodes)]
    public async Task<ActionResult<ApiResponse<ProductBarcodeDto>>> SetPrimary(int id, int barcodeId, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<ProductBarcodeDto>.Ok(await productBarcodeService.SetPrimaryAsync(id, barcodeId, cancellationToken), "Primary barkod değiştirildi."));
    }

    [HttpPost("{id:int}/generate-barcode")]
    [Authorize(Policy = BarcodePermissions.CanGenerateInternalBarcode)]
    public async Task<ActionResult<ApiResponse<ProductBarcodeDto>>> GenerateProductBarcode(int id, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<ProductBarcodeDto>.Ok(await productBarcodeService.GenerateInternalAsync(id, cancellationToken), "Dahili barkod üretildi."));
    }

    [HttpPost("barcode-labels/generated")]
    [Authorize(Policy = BarcodePermissions.CanPrintBarcodeLabels)]
    public async Task<ActionResult<ApiResponse<object>>> LabelsGenerated(int[] productIds, CancellationToken cancellationToken)
    {
        await productBarcodeService.RecordLabelsGeneratedAsync(productIds, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { count = productIds.Distinct().Count() }));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Update(int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var result = await productService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(result));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken cancellationToken)
    {
        await productService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { id }, "Ürün pasif hale getirildi."));
    }
}
