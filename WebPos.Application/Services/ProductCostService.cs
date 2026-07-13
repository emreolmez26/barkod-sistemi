using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class ProductCostService
{
    public decimal ApplyWeightedAveragePurchase(Product product, decimal previousStock, decimal purchasedQuantity, decimal unitCost)
    {
        if (purchasedQuantity <= 0)
        {
            return product.PurchasePrice;
        }

        var totalQuantity = previousStock + purchasedQuantity;
        var newCost = totalQuantity <= 0
            ? unitCost
            : ((previousStock * product.PurchasePrice) + (purchasedQuantity * unitCost)) / totalQuantity;

        product.PurchasePrice = Math.Round(newCost, 2, MidpointRounding.AwayFromZero);
        return product.PurchasePrice;
    }
}
