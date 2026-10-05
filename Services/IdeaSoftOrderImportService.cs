using ClosedXML.Excel;
using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace MasterChefSalesCRM.Services;

public sealed class IdeaSoftOrderImportService
{
    private readonly ApplicationDbContext _context;

    public IdeaSoftOrderImportService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IdeaSoftOrderImportResult> ImportAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "IdeaSoft sipariş Excel dosyası bulunamadı.",
                filePath);
        }

        using var workbook = new XLWorkbook(filePath);
        var sheet = workbook.Worksheets.First();

        var headerMap = sheet.Row(1)
            .CellsUsed()
            .ToDictionary(
                x => x.GetString().Trim(),
                x => x.Address.ColumnNumber,
                StringComparer.OrdinalIgnoreCase);

        string Cell(IXLRow row, string header)
        {
            if (!headerMap.TryGetValue(header, out var column))
                return "";

            return row.Cell(column)
                .GetFormattedString()
                .Trim();
        }

        // --------------------------------------------------
        // MÜŞTERİLER
        // --------------------------------------------------

        var customers =
            await _context.Customers
                .ToListAsync(cancellationToken);

        var customersByEmail =
            customers
                .Where(x => !string.IsNullOrWhiteSpace(x.Email))
                .GroupBy(
                    x => x.Email!.Trim().ToLowerInvariant())
                .ToDictionary(
                    x => x.Key,
                    x => x.OrderByDescending(
                            c => c.IdeaSoftMemberId.HasValue)
                        .First());

        // --------------------------------------------------
        // MEVCUT IDEASOFT SİPARİŞLER
        // --------------------------------------------------

        var existingOrders =
            await _context.Orders
                .Where(x =>
                    x.IdeaSoftOrderId != null)
                .ToListAsync(cancellationToken);

        var ordersByIdeaSoftId =
            existingOrders.ToDictionary(
                x => x.IdeaSoftOrderId!.Value);

        // Import tekrar çalışırsa eski satırları yeniden kuracağız.
        var existingOrderIds =
            existingOrders
                .Select(x => x.Id)
                .ToList();

        if (existingOrderIds.Count > 0)
        {
            var oldItems =
                await _context.OrderItems
                    .Where(x =>
                        existingOrderIds.Contains(x.OrderId))
                    .ToListAsync(cancellationToken);

            _context.OrderItems.RemoveRange(oldItems);
        }

        // --------------------------------------------------
        // ÜRÜN EŞLEŞTİRME
        // --------------------------------------------------

        var products =
            await _context.Products
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        var productsByCode =
            products
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.ProductCode))
                .GroupBy(
                    x => NormalizeKey(x.ProductCode))
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Key))
                .ToDictionary(
                    x => x.Key!,
                    x => x.First());

        var productsByBarcode =
            products
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Barcode))
                .GroupBy(
                    x => NormalizeKey(x.Barcode))
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Key))
                .ToDictionary(
                    x => x.Key!,
                    x => x.First());

        var productsByName =
            products
                .GroupBy(
                    x => NormalizeName(x.Name))
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Key))
                .ToDictionary(
                    x => x.Key!,
                    x => x.First());

        // --------------------------------------------------

        var addedOrders = 0;
        var updatedOrders = 0;
        var addedCustomers = 0;
        var matchedCustomers = 0;
        var itemCount = 0;
        var matchedProductItems = 0;
        var unmatchedProductItems = 0;

        decimal grossRevenue = 0;
        decimal refunds = 0;
        decimal netRevenue = 0;

        Order? currentOrder = null;

        var lastRow =
            sheet.LastRowUsed()?.RowNumber() ?? 1;

        for (var rowNumber = 2;
             rowNumber <= lastRow;
             rowNumber++)
        {
            var row = sheet.Row(rowNumber);

            var orderIdText = Cell(row, "Id");

            // --------------------------------------------------
            // YENİ SİPARİŞ BAŞLIĞI
            // --------------------------------------------------

            if (long.TryParse(orderIdText, out var ideaSoftOrderId))
            {
                var email =
                    Cell(row, "Email")
                        .Trim()
                        .ToLowerInvariant();

                var billingName =
                    NullIfEmpty(
                        WebUtility.HtmlDecode(
                            Cell(row, "Faturadaki İsim")));

                var mobile =
                    NullIfEmpty(
                        Cell(row, "Fatura Cep Telefonu"));

                var phone =
                    NullIfEmpty(
                        Cell(row, "Fatura Telefon"));

                var normalizedPhone =
                    NormalizePhone(
                        mobile ?? phone);

                Customer? customer = null;

                // Sipariş importunda otomatik müşteri birleştirme
                // yalnızca E-POSTA üzerinden yapılır.
                if (!string.IsNullOrWhiteSpace(email) &&
                    customersByEmail.TryGetValue(
                        email,
                        out var existingCustomer))
                {
                    customer = existingCustomer;
                    matchedCustomers++;
                }

                if (customer == null)
                {
                    var orderDateForCustomer =
                        ParseDate(
                            Cell(row, "Sipariş Tarihi"))
                        ?? DateTime.Now;

                    customer = new Customer
                    {
                        BusinessName =
                            billingName
                            ?? (!string.IsNullOrWhiteSpace(email)
                                ? email
                                : $"IdeaSoft Sipariş #{ideaSoftOrderId}"),

                        Email =
                            NullIfEmpty(email),

                        Phone =
                            normalizedPhone,

                        WhatsApp =
                            normalizedPhone,

                        Category =
                            "IdeaSoft Müşterisi",

                        City =
                            NullIfEmpty(
                                Cell(row, "Fatura Şehir")),

                        District =
                            NullIfEmpty(
                                Cell(row, "Fatura İlçe")),

                        Address =
                            NullIfEmpty(
                                Cell(row, "Fatura Adresi")),

                        Status = "Aktif",

                        ProspectCreatedAt =
                            orderDateForCustomer,

                        ConvertedAt =
                            orderDateForCustomer,

                        Source =
                            "IdeaSoftOrder",

                        Notes =
                            "IdeaSoft sipariş geçmişinden otomatik oluşturuldu."
                    };

                    _context.Customers.Add(customer);

                    if (!string.IsNullOrWhiteSpace(email))
                    {
                        customersByEmail[email] =
                            customer;
                    }

                    addedCustomers++;
                }
                else
                {
                    // Mevcut müşteri bilgisini zenginleştir.
                    if (string.IsNullOrWhiteSpace(customer.Phone))
                        customer.Phone = normalizedPhone;

                    if (string.IsNullOrWhiteSpace(customer.WhatsApp))
                        customer.WhatsApp = normalizedPhone;

                    if (string.IsNullOrWhiteSpace(customer.City))
                        customer.City =
                            NullIfEmpty(Cell(row, "Fatura Şehir"));

                    if (string.IsNullOrWhiteSpace(customer.District))
                        customer.District =
                            NullIfEmpty(Cell(row, "Fatura İlçe"));

                    if (string.IsNullOrWhiteSpace(customer.Address))
                        customer.Address =
                            NullIfEmpty(Cell(row, "Fatura Adresi"));

                    customer.UpdatedAt =
                        DateTime.Now;
                }

                var orderDate =
                    ParseDate(
                        Cell(row, "Sipariş Tarihi"))
                    ?? DateTime.Now;

                var totalAmount =
                    ParseMoney(
                        Cell(row, "Toplam Tutar"));

                var refundAmount =
                    ParseMoney(
                        Cell(row, "İade Bedeli"));

                var netAmount =
                    Math.Max(
                        0m,
                        totalAmount - refundAmount);

                if (ordersByIdeaSoftId.TryGetValue(
                    ideaSoftOrderId,
                    out var existingOrder))
                {
                    currentOrder = existingOrder;
                    updatedOrders++;
                }
                else
                {
                    currentOrder = new Order
                    {
                        IdeaSoftOrderId =
                            ideaSoftOrderId,

                        CreatedAt =
                            DateTime.Now,

                        Source =
                            "IdeaSoft"
                    };

                    _context.Orders.Add(currentOrder);

                    ordersByIdeaSoftId[
                        ideaSoftOrderId] =
                        currentOrder;

                    addedOrders++;
                }

                currentOrder.Customer =
                    customer;

                currentOrder.ReferenceNo =
                    Limit(
                        Cell(row, "Ref No"),
                        100);

                currentOrder.OrderDate =
                    orderDate;

                currentOrder.Status =
                    Limit(
                        Cell(row, "Sipariş Durumu"),
                        100)
                    ?? "Bilinmiyor";

                // Exportta ayrı ödeme durumu alanı yok.
                // Tahmin etmiyoruz.
                currentOrder.PaymentStatus =
                    "Bilinmiyor";

                currentOrder.TotalAmount =
                    totalAmount;

                currentOrder.RefundAmount =
                    refundAmount;

                currentOrder.NetAmount =
                    netAmount;

                currentOrder.Currency =
                    Limit(
                        Cell(row, "Kur"),
                        20)
                    ?? "TL";

                currentOrder.PaymentType =
                    Limit(
                        Cell(row, "Ödeme Türü"),
                        100);

                currentOrder.BankName =
                    Limit(
                        Cell(row, "Banka Adı"),
                        150);

                currentOrder.Installment =
                    ParseInt(
                        Cell(row, "Taksit"));

                currentOrder.ExtraTaxAmount =
                    ParseMoney(
                        Cell(row, "Toplam Ek Vergi"));

                currentOrder.CashOnDeliveryFee =
                    ParseMoney(
                        Cell(row, "Kapıda Ödeme Ücreti"));

                currentOrder.GiftWrapFee =
                    ParseMoney(
                        Cell(row, "Hediye Paketi Ücreti"));

                currentOrder.CargoNumber =
                    Limit(
                        Cell(row, "Kargo No"),
                        150);

                currentOrder.CargoProvider =
                    Limit(
                        Cell(row, "Kargo Sağlayıcısı"),
                        150);

                currentOrder.CargoCompany =
                    Limit(
                        Cell(row, "Kargo Firması"),
                        150);

                currentOrder.BillingName =
                    Limit(
                        billingName,
                        250);

                currentOrder.BillingCountry =
                    Limit(
                        Cell(row, "Fatura Ülke"),
                        100);

                currentOrder.BillingCity =
                    Limit(
                        Cell(row, "Fatura Şehir"),
                        100);

                currentOrder.BillingDistrict =
                    Limit(
                        Cell(row, "Fatura İlçe"),
                        100);

                currentOrder.BillingAddress =
                    Limit(
                        Cell(row, "Fatura Adresi"),
                        1000);

                currentOrder.BillingPhone =
                    Limit(phone, 50);

                currentOrder.BillingMobile =
                    Limit(mobile, 50);

                currentOrder.BillingTaxNumber =
                    Limit(
                        Cell(row, "Fatura Vergi Numarası"),
                        100);

                currentOrder.BillingTaxOffice =
                    Limit(
                        Cell(row, "Fatura Vergi Dairesi"),
                        150);

                currentOrder.ShippingName =
                    Limit(
                        Cell(row, "Teslimat İsim"),
                        250);

                currentOrder.ShippingCountry =
                    Limit(
                        Cell(row, "Teslimat Ülke"),
                        100);

                currentOrder.ShippingCity =
                    Limit(
                        Cell(row, "Teslimat Şehir"),
                        100);

                currentOrder.ShippingDistrict =
                    Limit(
                        Cell(row, "Teslimat İlçe"),
                        100);

                currentOrder.ShippingAddress =
                    Limit(
                        Cell(row, "Teslimat Adresi"),
                        1000);

                currentOrder.ShippingPhone =
                    Limit(
                        Cell(row, "Teslimat Telefon"),
                        50);

                currentOrder.ShippingMobile =
                    Limit(
                        Cell(row, "Teslimat Cep Telefonu"),
                        50);

                currentOrder.OrderNote =
                    Limit(
                        Cell(row, "Sipariş Notu"),
                        2000);

                currentOrder.DeliveryDate =
                    ParseDate(
                        Cell(row, "Teslimat Tarihi"));

                currentOrder.Source =
                    "IdeaSoft";

                currentOrder.UpdatedAt =
                    DateTime.Now;

                grossRevenue += totalAmount;
                refunds += refundAmount;
                netRevenue += netAmount;
            }

            // --------------------------------------------------
            // SİPARİŞ ÜRÜN SATIRI
            // --------------------------------------------------

            if (currentOrder == null)
                continue;

            var productName =
                WebUtility.HtmlDecode(
                    Cell(row, "Ürün Adı"))
                    .Trim();

            if (string.IsNullOrWhiteSpace(productName))
                continue;

            var productCode =
                NullIfEmpty(
                    Cell(row, "Stok Kodu"));

            var barcode =
                NullIfEmpty(
                    Cell(row, "Barkod"));

            Product? matchedProduct = null;

            if (!string.IsNullOrWhiteSpace(productCode))
            {
                productsByCode.TryGetValue(
                    NormalizeKey(productCode)!,
                    out matchedProduct);
            }

            if (matchedProduct == null &&
                !string.IsNullOrWhiteSpace(barcode))
            {
                productsByBarcode.TryGetValue(
                    NormalizeKey(barcode)!,
                    out matchedProduct);
            }

            if (matchedProduct == null)
            {
                productsByName.TryGetValue(
                    NormalizeName(productName)!,
                    out matchedProduct);
            }

            if (matchedProduct != null)
                matchedProductItems++;
            else
                unmatchedProductItems++;

            var quantity =
                ParseDecimal(
                    Cell(row, "Sipariş Miktarı"));

            if (quantity <= 0)
                quantity = 1;

            var lineTotal =
                ParseMoney(
                    Cell(row, "Toplam"));

            var vatRate =
                ParseDecimal(
                    Cell(row, "Kdv Oranı"));

            decimal subTotal;
            decimal vatAmount;

            // Satır toplamını KDV dahil kabul ediyoruz.
            if (vatRate > 0)
            {
                subTotal =
                    lineTotal /
                    (1m + (vatRate / 100m));

                vatAmount =
                    lineTotal - subTotal;
            }
            else
            {
                subTotal = lineTotal;
                vatAmount = 0m;
            }

            var unitPrice =
                quantity > 0
                    ? lineTotal / quantity
                    : lineTotal;

            var item = new OrderItem
            {
                Order =
                    currentOrder,

                ProductId =
                    matchedProduct?.Id,

                ProductName =
                    Limit(productName, 300)
                    ?? "Ürün",

                ProductCode =
                    Limit(productCode, 150),

                Barcode =
                    Limit(barcode, 150),

                Quantity =
                    quantity,

                UnitPrice =
                    Math.Round(unitPrice, 4),

                VatRate =
                    vatRate,

                SubTotal =
                    Math.Round(subTotal, 2),

                VatAmount =
                    Math.Round(vatAmount, 2),

                TotalAmount =
                    lineTotal,

                Source =
                    "IdeaSoft",

                CreatedAt =
                    DateTime.Now
            };

            _context.OrderItems.Add(item);

            itemCount++;
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        return new IdeaSoftOrderImportResult
        {
            Success = true,
            TotalOrders =
                addedOrders + updatedOrders,
            AddedOrders =
                addedOrders,
            UpdatedOrders =
                updatedOrders,
            OrderItems =
                itemCount,
            AddedCustomers =
                addedCustomers,
            MatchedCustomers =
                matchedCustomers,
            MatchedProductItems =
                matchedProductItems,
            UnmatchedProductItems =
                unmatchedProductItems,
            GrossRevenue =
                grossRevenue,
            RefundAmount =
                refunds,
            NetRevenue =
                netRevenue
        };
    }

    private static string? NullIfEmpty(string? value)
    {
        value = value?.Trim();

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static string? Limit(
        string? value,
        int maxLength)
    {
        value = NullIfEmpty(value);

        if (value == null)
            return null;

        return value.Length <= maxLength
            ? value
            : value[..maxLength];
    }

    private static string? NormalizeKey(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return Regex.Replace(
                value.Trim().ToLowerInvariant(),
                @"\s+",
                "");
    }

    private static string? NormalizeName(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value =
            WebUtility.HtmlDecode(value)
                .ToLowerInvariant();

        value =
            Regex.Replace(
                value,
                @"[^\p{L}\p{N}]+",
                " ");

        return Regex.Replace(
                value,
                @"\s+",
                " ")
            .Trim();
    }

    private static string? NormalizePhone(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var digits =
            Regex.Replace(value, @"\D", "");

        if (digits.StartsWith("0090"))
            digits = digits[2..];

        if (digits.Length == 11 &&
            digits.StartsWith("0"))
        {
            digits = "90" + digits[1..];
        }
        else if (digits.Length == 10 &&
                 digits.StartsWith("5"))
        {
            digits = "90" + digits;
        }

        if (digits.Length == 12 &&
            digits.StartsWith("90"))
        {
            return "+" + digits;
        }

        return value.Trim();
    }

    private static DateTime? ParseDate(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var culture =
            CultureInfo.GetCultureInfo("tr-TR");

        if (DateTime.TryParse(
            value,
            culture,
            DateTimeStyles.None,
            out var result))
        {
            return result;
        }

        return null;
    }

    private static decimal ParseMoney(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0m;

        var cleaned =
            Regex.Replace(
                value,
                @"[^\d,\.\-]",
                "");

        var culture =
            CultureInfo.GetCultureInfo("tr-TR");

        return decimal.TryParse(
            cleaned,
            NumberStyles.Any,
            culture,
            out var result)
                ? result
                : 0m;
    }

    private static decimal ParseDecimal(
        string? value)
    {
        return ParseMoney(value);
    }

    private static int? ParseInt(
        string? value)
    {
        var number =
            ParseDecimal(value);

        if (number < 0 ||
            number > int.MaxValue)
        {
            return null;
        }

        return (int)number;
    }
}

public sealed class IdeaSoftOrderImportResult
{
    public bool Success { get; set; }

    public int TotalOrders { get; set; }

    public int AddedOrders { get; set; }

    public int UpdatedOrders { get; set; }

    public int OrderItems { get; set; }

    public int AddedCustomers { get; set; }

    public int MatchedCustomers { get; set; }

    public int MatchedProductItems { get; set; }

    public int UnmatchedProductItems { get; set; }

    public decimal GrossRevenue { get; set; }

    public decimal RefundAmount { get; set; }

    public decimal NetRevenue { get; set; }
}
