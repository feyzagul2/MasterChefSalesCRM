using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers
{
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }


        // --------------------------------------------------
        // SİPARİŞ LİSTESİ
        // --------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            List<Order> orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Customer)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }


        // --------------------------------------------------
        // YENİ SİPARİŞ
        // --------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Create(
            int? customerId,
            int? opportunityId,
            int? offerId)
        {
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

            ViewBag.OpportunityId = opportunityId;
            ViewBag.OfferId = offerId;

            Order order = new Order();

            if (customerId.HasValue)
            {
                order.CustomerId = customerId.Value;
            }

            // --------------------------------------------------
            // KABUL EDİLEN TEKLİFTEN GELİYORSA
            // --------------------------------------------------

            if (offerId.HasValue)
            {
                Offer? offer = await _context.Offers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o =>
                        o.Id == offerId.Value &&
                        o.Status == "Kabul Edildi");

                if (offer == null)
                {
                    return BadRequest(
                        "Siparişe dönüştürülebilecek kabul edilmiş teklif bulunamadı."
                    );
                }

                if (offer.CustomerId.HasValue)
                {
                    order.CustomerId = offer.CustomerId.Value;
                }

                ViewBag.OpportunityId =
                    offer.OpportunityId ?? opportunityId;

                List<OfferItem> offerItems =
                    await _context.OfferItems
                        .AsNoTracking()
                        .Where(i => i.OfferId == offer.Id)
                        .OrderBy(i => i.Id)
                        .ToListAsync();

                ViewBag.OfferItems = offerItems;
                ViewBag.SourceOffer = offer;
            }

            return View(order);
        }


        // --------------------------------------------------
        // SİPARİŞ KAYDET
        // --------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Order order,
            List<OrderItem> items,
            int? opportunityId,
            int? offerId)
        {
            // --------------------------------------------------
            // MÜŞTERİ KONTROLÜ
            // --------------------------------------------------

            bool customerExists = await _context.Customers
                .AnyAsync(c => c.Id == order.CustomerId);

            if (!customerExists)
            {
                return BadRequest(
                    "Geçerli bir müşteri seçilmedi."
                );
            }

            // --------------------------------------------------
            // KABUL EDİLMİŞ TEKLİF VAR MI?
            // --------------------------------------------------

            Offer? sourceOffer = null;
            List<OfferItem> sourceOfferItems = new();

            if (offerId.HasValue)
            {
                sourceOffer = await _context.Offers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o =>
                        o.Id == offerId.Value &&
                        o.Status == "Kabul Edildi");

                if (sourceOffer == null)
                {
                    return BadRequest(
                        "Siparişe dönüştürülebilecek kabul edilmiş teklif bulunamadı."
                    );
                }

                if (sourceOffer.CustomerId.HasValue &&
                    sourceOffer.CustomerId.Value != order.CustomerId)
                {
                    return BadRequest(
                        "Teklif ile seçilen müşteri eşleşmiyor."
                    );
                }

                sourceOfferItems = await _context.OfferItems
                    .AsNoTracking()
                    .Where(i => i.OfferId == sourceOffer.Id)
                    .OrderBy(i => i.Id)
                    .ToListAsync();

                if (sourceOfferItems.Count == 0)
                {
                    return BadRequest(
                        "Kabul edilen teklifte ürün bulunamadı."
                    );
                }
            }
            else
            {
                if (items == null || items.Count == 0)
                {
                    return BadRequest(
                        "Siparişe en az bir ürün eklenmelidir."
                    );
                }
            }


            decimal orderTotal = 0;


            // --------------------------------------------------
            // NORMAL SİPARİŞ
            // --------------------------------------------------

            if (sourceOffer == null)
            {
                foreach (OrderItem item in items)
                {
                    Product? product = await _context.Products
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p =>
                            p.Id == item.ProductId &&
                            p.IsActive);

                    if (product == null)
                    {
                        return BadRequest(
                            "Siparişte geçersiz veya pasif bir ürün bulunuyor."
                        );
                    }

                    if (item.Quantity <= 0)
                    {
                        return BadRequest(
                            "Ürün miktarı sıfırdan büyük olmalıdır."
                        );
                    }

                    decimal unitPrice = product.SalePrice;
                    decimal discountRate = 0m;
                    decimal discountAmount = 0m;
                    decimal vatRate = product.VatRate;

                    decimal grossAmount =
                        item.Quantity * unitPrice;

                    decimal subTotal =
                        grossAmount - discountAmount;

                    decimal vatAmount =
                        subTotal * (vatRate / 100m);

                    decimal totalAmount =
                        subTotal + vatAmount;

                    item.Id = 0;

                    item.ProductName =
                        product.Name;

                    item.PackageSize =
                        product.PackageSize;

                    item.UnitPrice =
                        unitPrice;

                    item.DiscountRate =
                        discountRate;

                    item.DiscountAmount =
                        discountAmount;

                    item.VatRate =
                        vatRate;

                    item.SubTotal =
                        subTotal;

                    item.VatAmount =
                        vatAmount;

                    item.TotalAmount =
                        totalAmount;

                    item.CreatedAt =
                        DateTime.Now;

                    orderTotal += totalAmount;
                }
            }


            // --------------------------------------------------
            // KABUL EDİLMİŞ TEKLİFTEN SİPARİŞ
            // --------------------------------------------------

            else
            {
                List<OrderItem> convertedItems = new();

                foreach (OfferItem offerItem in sourceOfferItems)
                {
                    Product? product = await _context.Products
                        .AsNoTracking()
                        .FirstOrDefaultAsync(p =>
                            p.Id == offerItem.ProductId &&
                            p.IsActive);

                    if (product == null)
                    {
                        return BadRequest(
                            $"Teklifteki '{offerItem.ProductName}' ürünü artık aktif değil."
                        );
                    }

                    if (offerItem.Quantity <= 0)
                    {
                        return BadRequest(
                            "Teklifte geçersiz ürün miktarı bulunuyor."
                        );
                    }

                    OrderItem orderItem = new OrderItem
                    {
                        ProductId =
                            offerItem.ProductId,

                        ProductName =
                            offerItem.ProductName,

                        PackageSize =
                            offerItem.PackageSize,

                        Quantity =
                            offerItem.Quantity,

                        // Teklifte kabul edilmiş fiyat
                        UnitPrice =
                            offerItem.UnitPrice,

                        // Teklifte kabul edilmiş iskonto
                        DiscountRate =
                            offerItem.DiscountRate,

                        DiscountAmount =
                            offerItem.DiscountAmount,

                        // Teklifte kabul edilmiş KDV
                        VatRate =
                            offerItem.VatRate,

                        SubTotal =
                            offerItem.SubTotal,

                        VatAmount =
                            offerItem.VatAmount,

                        TotalAmount =
                            offerItem.TotalAmount,

                        CreatedAt =
                            DateTime.Now
                    };

                    convertedItems.Add(orderItem);

                    orderTotal +=
                        orderItem.TotalAmount;
                }

                items = convertedItems;

                opportunityId =
                    sourceOffer.OpportunityId ??
                    opportunityId;
            }


            // --------------------------------------------------
            // SİPARİŞ ANA KAYDI
            // --------------------------------------------------

            order.Id = 0;
            order.TotalAmount = orderTotal;
            order.Status = "Yeni";
            order.PaymentStatus = "Bekliyor";
            order.CreatedAt = DateTime.Now;
            order.UpdatedAt = null;

            _context.Orders.Add(order);

            await _context.SaveChangesAsync();


            // --------------------------------------------------
            // SİPARİŞ ÜRÜNLERİ
            // --------------------------------------------------

            foreach (OrderItem item in items)
            {
                item.Id = 0;
                item.OrderId = order.Id;

                _context.OrderItems.Add(item);
            }

            await _context.SaveChangesAsync();


            // --------------------------------------------------
            // SİPARİŞ BİR SATIŞ FIRSATINDAN GELDİYSE
            // --------------------------------------------------

            if (opportunityId.HasValue)
            {
                Opportunity? opportunity =
                    await _context.Opportunities
                        .FirstOrDefaultAsync(o =>
                            o.Id == opportunityId.Value);

                if (opportunity != null)
                {
                    opportunity.Stage =
                        "Sipariş Verdi";

                    opportunity.CustomerId =
                        order.CustomerId;

                    opportunity.ClosedAt =
                        DateTime.Now;

                    opportunity.UpdatedAt =
                        DateTime.Now;

                    await _context.SaveChangesAsync();
                }
            }


            return RedirectToAction(nameof(Index));
        }


        // --------------------------------------------------
        // SİPARİŞ DETAYI
        // --------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            Order? order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Customer)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            List<OrderItem> items =
                await _context.OrderItems
                    .AsNoTracking()
                    .Where(i => i.OrderId == id)
                    .OrderBy(i => i.Id)
                    .ToListAsync();

            ViewBag.OrderItems = items;

            return View(order);
        }
    }
}