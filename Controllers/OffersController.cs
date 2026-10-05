using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MasterChefSalesCRM.Controllers
{
    public class OffersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OffersController(ApplicationDbContext context)
        {
            _context = context;
        }

      [HttpGet]
public async Task<IActionResult> Index(
    string? search,
    string? status,
    string? city)
{
    IQueryable<Offer> query = _context.Offers
        .AsNoTracking()
        .Include(o => o.Customer)
        .Include(o => o.Prospect)
        .Include(o => o.Opportunity);

    // --------------------------------------------------
    // ARAMA
    // --------------------------------------------------

    if (!string.IsNullOrWhiteSpace(search))
    {
        search = search.Trim();

        query = query.Where(o =>
            o.OfferNumber.Contains(search) ||
            o.BusinessName.Contains(search) ||
            (o.Phone != null && o.Phone.Contains(search)));
    }

    // --------------------------------------------------
    // DURUM FİLTRESİ
    // --------------------------------------------------

    if (!string.IsNullOrWhiteSpace(status))
    {
        query = query.Where(o =>
            o.Status == status);
    }

    // --------------------------------------------------
    // ŞEHİR FİLTRESİ
    // --------------------------------------------------

    if (!string.IsNullOrWhiteSpace(city))
    {
        query = query.Where(o =>
            o.City == city);
    }

    // --------------------------------------------------
    // GERÇEK ŞEHİR LİSTESİ
    // --------------------------------------------------

    ViewBag.Cities = await _context.Offers
        .AsNoTracking()
        .Where(o =>
            o.City != null &&
            o.City != "")
        .Select(o => o.City!)
        .Distinct()
        .OrderBy(c => c)
        .ToListAsync();

    // --------------------------------------------------
    // SEÇİLİ FİLTRELERİ VIEW'A GÖNDER
    // --------------------------------------------------

    ViewBag.Search = search;
    ViewBag.Status = status;
    ViewBag.City = city;

    // --------------------------------------------------
    // TEKLİFLER
    // --------------------------------------------------

    List<Offer> offers = await query
        .OrderByDescending(o => o.CreatedAt)
        .ToListAsync();

    return View(offers);
}
        [HttpGet]
        public async Task<IActionResult> Create(
            int? prospectId,
            int? customerId,
            int? opportunityId)
        {
            ViewBag.Prospects = await _context.Prospects
                .AsNoTracking()
                .Where(p =>
                    p.Status != "Müşteri Oldu" &&
                    p.Status != "İlgilenmiyor")
                .OrderBy(p => p.BusinessName)
                .ToListAsync();

            ViewBag.Customers = await _context.Customers
                .AsNoTracking()
                .Where(c => c.Status == "Aktif")
                .OrderBy(c => c.BusinessName)
                .ToListAsync();

            ViewBag.Products = await _context.Products
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync();

            Offer offer = new Offer
            {
                ProspectId = prospectId,
                CustomerId = customerId,
                OpportunityId = opportunityId,
                ValidUntil = DateTime.Today.AddDays(15)
            };

            return View(offer);
        }
        [HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(
    Offer offer,
    List<OfferItem> items)
{
    // Firma seçilmiş mi?
    Prospect? prospect = null;
    Customer? customer = null;

    if (offer.ProspectId.HasValue)
    {
        prospect = await _context.Prospects
            .FirstOrDefaultAsync(p =>
                p.Id == offer.ProspectId.Value &&
                p.Status != "Müşteri Oldu" &&
                p.Status != "İlgilenmiyor");
    }

    if (offer.CustomerId.HasValue)
    {
        customer = await _context.Customers
            .FirstOrDefaultAsync(c =>
                c.Id == offer.CustomerId.Value &&
                c.Status == "Aktif");
    }

    // Aynı anda ikisi seçilemez
    if ((prospect == null && customer == null) ||
        (prospect != null && customer != null))
    {
        return BadRequest("Teklif için geçerli bir firma seçilmelidir.");
    }

    // En az bir ürün olmalı
    if (items == null || items.Count == 0)
    {
        return BadRequest("Teklife en az bir ürün eklenmelidir.");
    }

    // Firma bilgilerini teklif üzerine kopyala
    if (prospect != null)
    {
        offer.BusinessName = prospect.BusinessName;
        offer.Category = prospect.Category;
        offer.City = prospect.City;
        offer.District = prospect.District;
        offer.Phone = prospect.Phone;
        offer.ResponsiblePerson = prospect.ResponsiblePerson;

        offer.CustomerId = null;
    }
    else if (customer != null)
    {
        offer.BusinessName = customer.BusinessName;
        offer.Category = customer.Category;
        offer.City = customer.City;
        offer.District = customer.District;
        offer.Phone = customer.Phone;
        offer.ResponsiblePerson = customer.ResponsiblePerson;

        offer.ProspectId = null;
    }

    decimal offerSubTotal = 0;
    decimal offerDiscount = 0;
    decimal offerVat = 0;
    decimal offerTotal = 0;

    foreach (OfferItem item in items)
    {
        Product? product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == item.ProductId &&
                p.IsActive);

        if (product == null)
        {
            return BadRequest("Teklifte geçersiz veya pasif bir ürün bulunuyor.");
        }

        if (item.Quantity <= 0)
        {
            return BadRequest("Ürün miktarı sıfırdan büyük olmalıdır.");
        }

        if (item.DiscountRate < 0 || item.DiscountRate > 100)
        {
            return BadRequest("İskonto oranı 0 ile 100 arasında olmalıdır.");
        }

        // Fiyat ve KDV'yi tarayıcıdan gelen değere güvenmeden
        // ürün kartından tekrar alıyoruz.
        decimal unitPrice = product.SalePrice;
        decimal vatRate = product.VatRate;

        decimal grossAmount =
            item.Quantity * unitPrice;

        decimal discountAmount =
            grossAmount * (item.DiscountRate / 100m);

        decimal subTotal =
            grossAmount - discountAmount;

        decimal vatAmount =
            subTotal * (vatRate / 100m);

        decimal totalAmount =
            subTotal + vatAmount;

        item.Id = 0;
        item.ProductName = product.Name;
        item.PackageSize = product.PackageSize;
        item.UnitPrice = unitPrice;
        item.VatRate = vatRate;
        item.DiscountAmount = discountAmount;
        item.SubTotal = subTotal;
        item.VatAmount = vatAmount;
        item.TotalAmount = totalAmount;
        item.CreatedAt = DateTime.Now;

        offerSubTotal += grossAmount;
        offerDiscount += discountAmount;
        offerVat += vatAmount;
        offerTotal += totalAmount;
    }

    // Teklif ana kaydı
    offer.Id = 0;
    offer.OfferNumber =
        $"TKL-{DateTime.Now:yyyyMMddHHmmssfff}";

    offer.Status = "Taslak";
    offer.SubTotal = offerSubTotal;
    offer.DiscountAmount = offerDiscount;
    offer.VatAmount = offerVat;
    offer.TotalAmount = offerTotal;
    offer.CreatedAt = DateTime.Now;
    offer.UpdatedAt = null;

    _context.Offers.Add(offer);

    await _context.SaveChangesAsync();

    // Teklif ürünleri
    foreach (OfferItem item in items)
    {
        item.OfferId = offer.Id;
        _context.OfferItems.Add(item);
    }

    await _context.SaveChangesAsync();

    return RedirectToAction(nameof(Index));
}
[HttpGet]
public async Task<IActionResult> Details(int id)
{
    Offer? offer = await _context.Offers
        .AsNoTracking()
        .Include(o => o.Customer)
        .Include(o => o.Prospect)
        .Include(o => o.Opportunity)
        .FirstOrDefaultAsync(o => o.Id == id);

    if (offer == null)
    {
        return NotFound();
    }

    List<OfferItem> items = await _context.OfferItems
        .AsNoTracking()
        .Include(i => i.Product)
        .Where(i => i.OfferId == id)
        .OrderBy(i => i.Id)
        .ToListAsync();

    ViewBag.Items = items;

    return View(offer);
}
    
    [HttpGet]
public async Task<IActionResult> Pdf(int id)
{
    Offer? offer = await _context.Offers
        .AsNoTracking()
        .Include(o => o.Customer)
        .Include(o => o.Prospect)
        .FirstOrDefaultAsync(o => o.Id == id);

    if (offer == null)
    {
        return NotFound();
    }

    List<OfferItem> items = await _context.OfferItems
        .AsNoTracking()
        .Where(i => i.OfferId == id)
        .OrderBy(i => i.Id)
        .ToListAsync();

    QuestPDF.Settings.License = LicenseType.Community;

    byte[] pdfBytes = Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(35);

            page.DefaultTextStyle(x =>
                x.FontSize(10)
                 .FontFamily("Lato"));

            // --------------------------------------------------
            // ÜST BAŞLIK
            // --------------------------------------------------

            page.Header().Column(header =>
            {
                header.Item().Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item()
                            .Text("MASTER CHEF®")
                            .FontSize(24)
                            .Bold();

                        left.Item()
                            .Text("PROFESYONEL SOS ÇÖZÜMLERİ")
                            .FontSize(9);
                    });

                    row.ConstantItem(180)
                        .AlignRight()
                        .Column(right =>
                        {
                            right.Item()
                                .AlignRight()
                                .Text("FİYAT TEKLİFİ")
                                .FontSize(18)
                                .Bold();

                            right.Item()
                                .AlignRight()
                                .Text($"Teklif No: {offer.OfferNumber}");

                            right.Item()
                                .AlignRight()
                                .Text(
                                    $"Tarih: {offer.CreatedAt:dd.MM.yyyy}"
                                );
                        });
                });

                header.Item()
                    .PaddingTop(12)
                    .LineHorizontal(1);
            });

            // --------------------------------------------------
            // İÇERİK
            // --------------------------------------------------

            page.Content()
                .PaddingVertical(20)
                .Column(column =>
                {
                    // Firma bilgileri
                    column.Item()
                        .Text("MÜŞTERİ BİLGİLERİ")
                        .FontSize(12)
                        .Bold();

                    column.Item()
                        .PaddingTop(8)
                        .Border(1)
                        .BorderColor(Colors.Grey.Lighten2)
                        .Padding(12)
                        .Column(info =>
                        {
                            info.Item()
                                .Text(offer.BusinessName)
                                .Bold()
                                .FontSize(12);

                            if (!string.IsNullOrWhiteSpace(offer.Category))
                            {
                                info.Item()
                                    .Text($"Kategori: {offer.Category}");
                            }

                            string location =
                                string.Join(
                                    " / ",
                                    new[]
                                    {
                                        offer.City,
                                        offer.District
                                    }
                                    .Where(x =>
                                        !string.IsNullOrWhiteSpace(x))
                                );

                            if (!string.IsNullOrWhiteSpace(location))
                            {
                                info.Item()
                                    .Text($"Konum: {location}");
                            }

                            if (!string.IsNullOrWhiteSpace(offer.Phone))
                            {
                                info.Item()
                                    .Text($"Telefon: {offer.Phone}");
                            }

                            if (!string.IsNullOrWhiteSpace(
                                    offer.ResponsiblePerson))
                            {
                                info.Item()
                                    .Text(
                                        $"Yetkili: {offer.ResponsiblePerson}"
                                    );
                            }
                        });

                    column.Item().PaddingTop(20);

                    // Ürün tablosu
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell()
                                .Background(Colors.Grey.Lighten3)
                                .Padding(7)
                                .Text("Ürün")
                                .Bold();

                            header.Cell()
                                .Background(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text("Miktar")
                                .Bold();

                            header.Cell()
                                .Background(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text("Birim Fiyat")
                                .Bold();

                            header.Cell()
                                .Background(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text("KDV")
                                .Bold();

                            header.Cell()
                                .Background(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text("Toplam")
                                .Bold();
                        });

                        foreach (OfferItem item in items)
                        {
                            table.Cell()
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten3)
                                .Padding(7)
                                .Column(product =>
                                {
                                    product.Item()
                                        .Text(item.ProductName)
                                        .Bold();

                                    if (!string.IsNullOrWhiteSpace(
                                            item.PackageSize))
                                    {
                                        product.Item()
                                            .Text(item.PackageSize)
                                            .FontSize(8);
                                    }
                                });

                            table.Cell()
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text(
                                    item.Quantity.ToString("N2")
                                );

                            table.Cell()
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text(
                                    $"{item.UnitPrice:N2} TL"
                                );

                            table.Cell()
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text(
                                    $"%{item.VatRate:N0}"
                                );

                            table.Cell()
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten3)
                                .Padding(7)
                                .AlignRight()
                                .Text(
                                    $"{item.TotalAmount:N2} TL"
                                );
                        }
                    });

                    // Toplamlar
                    column.Item()
                        .PaddingTop(20)
                        .AlignRight()
                        .Width(250)
                        .Column(totals =>
                        {
                            totals.Item().Row(row =>
                            {
                                row.RelativeItem()
                                    .Text("Ara Toplam:");

                                row.ConstantItem(110)
                                    .AlignRight()
                                    .Text(
                                        $"{offer.SubTotal:N2} TL"
                                    );
                            });

                            if (offer.DiscountAmount > 0)
                            {
                                totals.Item().Row(row =>
                                {
                                    row.RelativeItem()
                                        .Text("İskonto:");

                                    row.ConstantItem(110)
                                        .AlignRight()
                                        .Text(
                                            $"-{offer.DiscountAmount:N2} TL"
                                        );
                                });
                            }

                            totals.Item().Row(row =>
                            {
                                row.RelativeItem()
                                    .Text("KDV:");

                                row.ConstantItem(110)
                                    .AlignRight()
                                    .Text(
                                        $"{offer.VatAmount:N2} TL"
                                    );
                            });

                            totals.Item()
                                .PaddingTop(8)
                                .LineHorizontal(1);

                            totals.Item()
                                .PaddingTop(8)
                                .Row(row =>
                                {
                                    row.RelativeItem()
                                        .Text("GENEL TOPLAM")
                                        .Bold()
                                        .FontSize(12);

                                    row.ConstantItem(110)
                                        .AlignRight()
                                        .Text(
                                            $"{offer.TotalAmount:N2} TL"
                                        )
                                        .Bold()
                                        .FontSize(12);
                                });
                        });

                    // Geçerlilik
                    if (offer.ValidUntil.HasValue)
                    {
                        column.Item()
                            .PaddingTop(25)
                            .Text(
                                $"Teklif Geçerlilik Tarihi: " +
                                $"{offer.ValidUntil.Value:dd.MM.yyyy}"
                            )
                            .Bold();
                    }

                    // Not
                    if (!string.IsNullOrWhiteSpace(offer.Notes))
                    {
                        column.Item()
                            .PaddingTop(15)
                            .Text("Notlar")
                            .Bold();

                        column.Item()
                            .PaddingTop(4)
                            .Text(offer.Notes);
                    }
                });

            // --------------------------------------------------
            // ALT BİLGİ
            // --------------------------------------------------

            page.Footer()
                .BorderTop(1)
                .BorderColor(Colors.Grey.Lighten2)
                .PaddingTop(8)
                .Row(row =>
                {
                    row.RelativeItem()
                        .Text(
                            "MASTER CHEF® | ATS DOĞAL ÜRÜNLER"
                        )
                        .FontSize(8);

                    row.RelativeItem()
                        .AlignRight()
                        .Text(text =>
                        {
                            text.Span("Sayfa ");
                            text.CurrentPageNumber();
                            text.Span(" / ");
                            text.TotalPages();
                        });
                });
              });
    })
    .GeneratePdf();

    string safeOfferNumber =
        string.IsNullOrWhiteSpace(offer.OfferNumber)
            ? $"Teklif-{offer.Id}"
            : offer.OfferNumber;

    return File(
        pdfBytes,
        "application/pdf",
        $"{safeOfferNumber}.pdf"
    );
}

[HttpGet]
public async Task<IActionResult> SendWhatsApp(int id)
{
    Offer? offer = await _context.Offers
        .FirstOrDefaultAsync(o => o.Id == id);

    if (offer == null)
    {
        return NotFound();
    }

    // Telefon numarasını WhatsApp formatına getir
    string phone = offer.Phone ?? "";

    phone = new string(phone.Where(char.IsDigit).ToArray());

    if (phone.StartsWith("0"))
    {
        phone = "90" + phone.Substring(1);
    }
    else if (!phone.StartsWith("90"))
    {
        phone = "90" + phone;
    }

    if (string.IsNullOrWhiteSpace(phone))
    {
        return BadRequest("Bu teklif için telefon numarası bulunamadı.");
    }

    // Teklifi gönderildi olarak kaydet
    if (offer.Status == "Taslak")
    {
        offer.Status = "Gönderildi";
        offer.SentAt = DateTime.Now;
        offer.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();
    }

  string message =
    $"Merhaba,\n\n" +
    $"*MASTER CHEF® Fiyat Teklifi*\n\n" +
    $"Teklif No: {offer.OfferNumber}\n" +
    $"Teklif Tutarı: {offer.TotalAmount:N2} TL\n";

if (offer.ValidUntil.HasValue)
{
    message +=
        $"Geçerlilik Tarihi: {offer.ValidUntil.Value:dd.MM.yyyy}\n";
}

message +=
    $"\nDetaylı fiyat teklifimizi sizinle paylaşıyoruz.\n\n" +
    $"İyi çalışmalar dileriz.\n" +
    $"*MASTER CHEF®*";
    string whatsappUrl =
        $"https://wa.me/{phone}?text={Uri.EscapeDataString(message)}";

 return Redirect(whatsappUrl);
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> ChangeStatus(int id, string status)
{
    Offer? offer = await _context.Offers
        .FirstOrDefaultAsync(o => o.Id == id);

    if (offer == null)
    {
        return NotFound();
    }

    string[] allowedStatuses =
    {
        "Taslak",
        "Gönderildi",
        "Kabul Edildi",
        "Reddedildi"
    };

    if (!allowedStatuses.Contains(status))
    {
        return BadRequest("Geçersiz teklif durumu.");
    }

    DateTime now = DateTime.Now;

    offer.Status = status;
    offer.UpdatedAt = now;

    if (status == "Gönderildi")
    {
        offer.SentAt ??= now;
        offer.AcceptedAt = null;
        offer.RejectedAt = null;
    }
    else if (status == "Kabul Edildi")
    {
        offer.AcceptedAt = now;
        offer.RejectedAt = null;

        await _context.SaveChangesAsync();

        return RedirectToAction(
            "Create",
            "Orders",
            new
            {
                customerId = offer.CustomerId,
                opportunityId = offer.OpportunityId,
                offerId = offer.Id
            }
        );
    }
    else if (status == "Reddedildi")
    {
        offer.RejectedAt = now;
        offer.AcceptedAt = null;
    }
    else if (status == "Taslak")
    {
        offer.SentAt = null;
        offer.AcceptedAt = null;
        offer.RejectedAt = null;
    }

    await _context.SaveChangesAsync();

    return RedirectToAction(nameof(Details), new { id = offer.Id });
}
}
}