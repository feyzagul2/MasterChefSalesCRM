using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers
{
    public class CustomersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomersController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var customers =
                await _context.Customers
                    .AsNoTracking()
                    .ToListAsync();

            var orderRows =
                await _context.Orders
                    .AsNoTracking()
                    .Select(x => new
                    {
                        x.CustomerId,
                        x.OrderDate,
                        x.TotalAmount,
                        x.RefundAmount,
                        x.NetAmount
                    })
                    .ToListAsync();

            var summaries =
                orderRows
                    .GroupBy(x => x.CustomerId)
                    .Select(g =>
                        new CustomerOrderSummary
                        {
                            CustomerId = g.Key,

                            OrderCount =
                                g.Count(),

                            GrossSpend =
                                g.Sum(x =>
                                    x.TotalAmount),

                            RefundAmount =
                                g.Sum(x =>
                                    x.RefundAmount),

                            NetSpend =
                                g.Sum(x =>
                                    x.NetAmount != 0m ||
                                    x.RefundAmount != 0m
                                        ? x.NetAmount
                                        : x.TotalAmount),

                            FirstOrderDate =
                                g.Min(x =>
                                    x.OrderDate),

                            LastOrderDate =
                                g.Max(x =>
                                    x.OrderDate)
                        })
                    .ToDictionary(
                        x => x.CustomerId);

            ViewBag.OrderStats =
                summaries;

            customers =
                customers
                    .OrderByDescending(x =>
                        summaries.TryGetValue(
                            x.Id,
                            out var stat)
                                ? stat.NetSpend
                                : 0m)
                    .ThenBy(x =>
                        x.BusinessName)
                    .ToList();

            return View(customers);
        }


        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var customer =
                await _context.Customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Id == id);

            if (customer == null)
            {
                return NotFound();
            }

            var orders =
                await _context.Orders
                    .AsNoTracking()
                    .Where(x =>
                        x.CustomerId == id)
                    .OrderByDescending(x =>
                        x.OrderDate)
                    .ToListAsync();

            ViewBag.Orders =
                orders;

            ViewBag.OrderCount =
                orders.Count;

            ViewBag.GrossSpend =
                orders.Sum(x =>
                    x.TotalAmount);

            ViewBag.RefundAmount =
                orders.Sum(x =>
                    x.RefundAmount);

            ViewBag.NetSpend =
                orders.Sum(x =>
                    x.NetAmount != 0m ||
                    x.RefundAmount != 0m
                        ? x.NetAmount
                        : x.TotalAmount);

            ViewBag.AverageOrder =
                orders.Count > 0
                    ? (decimal)ViewBag.NetSpend /
                      orders.Count
                    : 0m;

            ViewBag.FirstOrderDate =
                orders.Count > 0
                    ? (DateTime?)orders.Min(x =>
                        x.OrderDate)
                    : null;

            ViewBag.LastOrderDate =
                orders.Count > 0
                    ? (DateTime?)orders.Max(x =>
                        x.OrderDate)
                    : null;

            List<ProspectInteraction> interactions =
                new();

            if (customer.ProspectId.HasValue)
            {
                interactions =
                    await _context
                        .ProspectInteractions
                        .AsNoTracking()
                        .Where(x =>
                            x.ProspectId ==
                            customer.ProspectId.Value)
                        .OrderByDescending(x =>
                            x.InteractionDate)
                        .ToListAsync();
            }

            ViewBag.Interactions =
                interactions;

            return View(customer);
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var customer =
                await _context.Customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Id == id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Customer customer)
        {
            if (!ModelState.IsValid)
            {
                return View(customer);
            }

            var existingCustomer =
                await _context.Customers
                    .FirstOrDefaultAsync(
                        x => x.Id == customer.Id);

            if (existingCustomer == null)
            {
                return NotFound();
            }

            existingCustomer.BusinessName =
                customer.BusinessName;

            existingCustomer.Category =
                customer.Category;

            existingCustomer.City =
                customer.City;

            existingCustomer.District =
                customer.District;

            existingCustomer.Phone =
                customer.Phone;

            existingCustomer.WhatsApp =
                customer.WhatsApp;

            existingCustomer.ResponsiblePerson =
                customer.ResponsiblePerson;

            existingCustomer.Address =
                customer.Address;

            existingCustomer.Notes =
                customer.Notes;

            existingCustomer.Status =
                customer.Status;

            existingCustomer.UpdatedAt =
                DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Details),
                new
                {
                    id =
                        existingCustomer.Id
                });
        }
    }
}

