using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers
{
    public class CustomersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // MÜŞTERİ LİSTESİ
        public async Task<IActionResult> Index()
        {
            List<Customer> customers = await _context.Customers
                .AsNoTracking()
                .OrderByDescending(c => c.ConvertedAt)
                .ToListAsync();

            return View(customers);
        }

        // MÜŞTERİ DETAYI
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            Customer? customer = await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
            {
                return NotFound();
            }

            List<ProspectInteraction> interactions = new();

            if (customer.ProspectId.HasValue)
            {
                interactions = await _context.ProspectInteractions
                    .AsNoTracking()
                    .Where(i => i.ProspectId == customer.ProspectId.Value)
                    .OrderByDescending(i => i.InteractionDate)
                    .ToListAsync();
            }

            ViewBag.Interactions = interactions;

            return View(customer);
        }

        // MÜŞTERİ DÜZENLEME SAYFASI
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Customer? customer = await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }

        // MÜŞTERİ DEĞİŞİKLİKLERİNİ KAYDET
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Customer customer)
        {
            if (!ModelState.IsValid)
            {
                return View(customer);
            }

            Customer? existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == customer.Id);

            if (existingCustomer == null)
            {
                return NotFound();
            }

            existingCustomer.BusinessName = customer.BusinessName;
            existingCustomer.Category = customer.Category;
            existingCustomer.City = customer.City;
            existingCustomer.District = customer.District;
            existingCustomer.Phone = customer.Phone;
            existingCustomer.WhatsApp = customer.WhatsApp;
            existingCustomer.ResponsiblePerson = customer.ResponsiblePerson;
            existingCustomer.Address = customer.Address;
            existingCustomer.Notes = customer.Notes;
            existingCustomer.Status = customer.Status;
            existingCustomer.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Details),
                new { id = existingCustomer.Id }
            );
        }
    }
}