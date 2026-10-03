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
            int? opportunityId)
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

            Order order = new Order();

            if (customerId.HasValue)
            {
                order.CustomerId = customerId.Value;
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
            int? opportunityId)
        {
            bool customerExists = await _context.Customers
                .AnyAsync(c => c.Id == order.CustomerId);

            if (!customerExists)
            {
                return BadRequest(
                    "Geçerli bir müşteri seçilmedi."
                );
            }

            if (items == null || items.Count == 0)
            {
                return BadRequest(
                    "Siparişe en az bir ürün eklenmelidir."
                );
            }

            decimal orderTotal = 0;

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
                decimal vatRate = product.VatRate;

                decimal subTotal =
                    item.Quantity * unitPrice;

                decimal vatAmount =
                    subTotal * (vatRate / 100m);

                decimal totalAmount =
                    subTotal + vatAmount;

                item.Id = 0;
                item.ProductName = product.Name;
                item.PackageSize = product.PackageSize;
                item.UnitPrice = unitPrice;
                item.VatRate = vatRate;
                item.SubTotal = subTotal;
                item.VatAmount = vatAmount;
                item.TotalAmount = totalAmount;
                item.CreatedAt = DateTime.Now;

                orderTotal += totalAmount;
            }

            order.Id = 0;
            order.TotalAmount = orderTotal;
            order.Status = "Yeni";
            order.PaymentStatus = "Bekliyor";
            order.CreatedAt = DateTime.Now;
            order.UpdatedAt = null;

            _context.Orders.Add(order);

            await _context.SaveChangesAsync();

            foreach (OrderItem item in items)
            {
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
                    opportunity.Stage = "Sipariş Verdi";
                    opportunity.CustomerId = order.CustomerId;
                    opportunity.ClosedAt = DateTime.Now;
                    opportunity.UpdatedAt = DateTime.Now;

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

            List<OrderItem> items = await _context.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == id)
                .OrderBy(i => i.Id)
                .ToListAsync();

            ViewBag.OrderItems = items;

            return View(order);
        }
    }
}