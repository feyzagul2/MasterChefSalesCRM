using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace MasterChefSalesCRM.Services;

public sealed class WooCommerceSyncService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly WooCommerceService _wooCommerceService;
    private readonly ILogger<WooCommerceSyncService> _logger;

    public WooCommerceSyncService(
        IServiceScopeFactory scopeFactory,
        WooCommerceService wooCommerceService,
        ILogger<WooCommerceSyncService> logger)
    {
        _scopeFactory = scopeFactory;
        _wooCommerceService = wooCommerceService;
        _logger = logger;
    }

    public async Task<WooCommerceSyncResult> SyncAsync(
        CancellationToken cancellationToken = default)
    {
        var wooProducts =
            await _wooCommerceService.GetAllProductsAsync(
                cancellationToken);

        using var scope =
            _scopeFactory.CreateScope();

        var context =
            scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

        var existingProducts =
            await context.Products
                .Where(x => x.WooCommerceId != null)
                .ToDictionaryAsync(
                    x => x.WooCommerceId!.Value,
                    cancellationToken);

        var added = 0;
        var updated = 0;
        var deleted = 0;
        var archived = 0;

        var incomingIds =
            wooProducts
                .Select(x => x.Id)
                .ToHashSet();

        foreach (var woo in wooProducts)
        {
            // WordPress tarafında çöp kutusuna taşınmış ürün
            if (string.Equals(
                woo.Status,
                "trash",
                StringComparison.OrdinalIgnoreCase))
            {
                if (existingProducts.TryGetValue(
                    woo.Id,
                    out var deletedProduct))
                {
                    var usedInOrder =
                        await context.OrderItems
                            .AnyAsync(
                                x => x.ProductId == deletedProduct.Id,
                                cancellationToken);

                    var usedInOffer =
                        await context.OfferItems
                            .AnyAsync(
                                x => x.ProductId == deletedProduct.Id,
                                cancellationToken);

                    if (!usedInOrder && !usedInOffer)
                    {
                        context.Products.Remove(
                            deletedProduct);

                        existingProducts.Remove(
                            woo.Id);

                        deleted++;
                    }
                    else
                    {
                        deletedProduct.IsActive = false;
                        deletedProduct.Source =
                            "WooCommerceArchived";
                        deletedProduct.UpdatedAt =
                            DateTime.Now;

                        archived++;
                    }
                }

                continue;
            }

            var category =
                woo.Categories
                    .FirstOrDefault()?
                    .Name;

            if (!string.IsNullOrWhiteSpace(category))
            {
                category =
                    WebUtility.HtmlDecode(category);
            }

            var image =
                woo.Images
                    .FirstOrDefault()?
                    .Src;

            var description =
                WooCommerceService.CleanHtml(
                    !string.IsNullOrWhiteSpace(
                        woo.ShortDescription)
                        ? woo.ShortDescription
                        : woo.Description);

            var productName =
                WebUtility.HtmlDecode(
                    woo.Name
                    ?? $"WooCommerce Ürün #{woo.Id}");

            if (productName.Length > 200)
                productName = productName[..200];

            if (category?.Length > 200)
                category = category[..200];

            if (description?.Length > 4000)
                description = description[..4000];

            var sku = woo.Sku;

            if (sku?.Length > 100)
                sku = sku[..100];

            if (existingProducts.TryGetValue(
                woo.Id,
                out var product))
            {
                product.Name = productName;
                product.ProductCode = sku;
                product.Category = category;

                product.SalePrice =
                    WooCommerceService.ParsePrice(
                        woo.Price);

                product.ImagePath = image;
                product.StockQuantity =
                    woo.StockQuantity;
                product.StockStatus =
                    woo.StockStatus;

                product.IsActive =
                    string.Equals(
                        woo.Status,
                        "publish",
                        StringComparison.OrdinalIgnoreCase);

                product.Notes = description;
                product.Source = "WooCommerce";
                product.UpdatedAt = DateTime.Now;

                updated++;
            }
            else
            {
                product = new Product
                {
                    WooCommerceId = woo.Id,
                    Name = productName,
                    ProductCode = sku,
                    Category = category,

                    SalePrice =
                        WooCommerceService.ParsePrice(
                            woo.Price),

                    VatRate = 0,
                    ImagePath = image,

                    StockQuantity =
                        woo.StockQuantity,

                    StockStatus =
                        woo.StockStatus,

                    IsActive =
                        string.Equals(
                            woo.Status,
                            "publish",
                            StringComparison.OrdinalIgnoreCase),

                    Notes = description,
                    Source = "WooCommerce",
                    CreatedAt = DateTime.Now
                };

                context.Products.Add(product);

                existingProducts[woo.Id] =
                    product;

                added++;
            }
        }

        // WooCommerce API artık ürünü hiç döndürmüyorsa:
        // kullanılmamışsa gerçekten sil,
        // eski sipariş/teklifte kullanıldıysa arşivle.
        foreach (var existing in
            existingProducts.Values.ToList())
        {
            if (!existing.WooCommerceId.HasValue)
                continue;

            if (incomingIds.Contains(
                existing.WooCommerceId.Value))
                continue;

            var usedInOrder =
                await context.OrderItems
                    .AnyAsync(
                        x => x.ProductId == existing.Id,
                        cancellationToken);

            var usedInOffer =
                await context.OfferItems
                    .AnyAsync(
                        x => x.ProductId == existing.Id,
                        cancellationToken);

            if (!usedInOrder && !usedInOffer)
            {
                context.Products.Remove(existing);
                deleted++;
            }
            else
            {
                existing.IsActive = false;
                existing.Source =
                    "WooCommerceArchived";
                existing.UpdatedAt =
                    DateTime.Now;

                archived++;
            }
        }

        await context.SaveChangesAsync(
            cancellationToken);

        _logger.LogInformation(
            "WooCommerce Sync - Added: {Added}, Updated: {Updated}, Deleted: {Deleted}, Archived: {Archived}",
            added,
            updated,
            deleted,
            archived);

        return new WooCommerceSyncResult
        {
            Success = true,
            TotalFromWooCommerce =
                wooProducts.Count,
            Added = added,
            Updated = updated,
            Deleted = deleted,
            Archived = archived,
            Message =
                "WooCommerce ürün senkronizasyonu tamamlandı."
        };
    }
}

public sealed class WooCommerceSyncResult
{
    public bool Success { get; set; }

    public int TotalFromWooCommerce { get; set; }

    public int Added { get; set; }

    public int Updated { get; set; }

    public int Deleted { get; set; }

    public int Archived { get; set; }

    public string Message { get; set; } = "";
}
