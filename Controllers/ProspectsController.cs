using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers
{
    public class ProspectsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProspectsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // --------------------------------------------------
        // POTANSİYEL MÜŞTERİ LİSTESİ
        // --------------------------------------------------

        public async Task<IActionResult> Index()
        {
            var prospects = await _context.Prospects
                .AsNoTracking()
                .Where(p => p.Status != "Müşteri Oldu")
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var prospectIds = prospects
                .Select(x => x.Id)
                .ToList();

            var interactions = await _context.ProspectInteractions
                .AsNoTracking()
                .Where(x => prospectIds.Contains(x.ProspectId))
                .OrderByDescending(x => x.InteractionDate)
                .ToListAsync();

            var latestInteractionByProspect =
                interactions
                    .GroupBy(x => x.ProspectId)
                    .ToDictionary(
                        x => x.Key,
                        x => x.First());

            var nextFollowUpByProspect =
                interactions
                    .Where(x => x.NextFollowUpDate.HasValue)
                    .GroupBy(x => x.ProspectId)
                    .ToDictionary(
                        x => x.Key,
                        x => x
                            .OrderByDescending(i => i.InteractionDate)
                            .Select(i => i.NextFollowUpDate)
                            .FirstOrDefault());

            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var todayFollowUps =
                nextFollowUpByProspect.Count(x =>
                    x.Value.HasValue &&
                    x.Value.Value >= today &&
                    x.Value.Value < tomorrow);

            var overdueFollowUps =
                nextFollowUpByProspect.Count(x =>
                    x.Value.HasValue &&
                    x.Value.Value < today);

            var interested =
                prospects.Count(x =>
                    x.Status == "İlgileniyor");

            var offers =
                prospects.Count(x =>
                    x.Status == "Teklif Gönderildi");

            var newProspects =
                prospects.Count(x =>
                    x.Status == "Yeni" ||
                    x.Status == "Aranacak");

            var monthStart =
                new DateTime(
                    DateTime.Now.Year,
                    DateTime.Now.Month,
                    1);

            var convertedThisMonth =
                await _context.Customers
                    .AsNoTracking()
                    .CountAsync(x =>
                        x.ProspectId.HasValue &&
                        x.ConvertedAt >= monthStart);

            ViewBag.LatestInteractionByProspect =
                latestInteractionByProspect;

            ViewBag.NextFollowUpByProspect =
                nextFollowUpByProspect;

            ViewBag.TotalProspects =
                prospects.Count;

            ViewBag.NewProspects =
                newProspects;

            ViewBag.TodayFollowUps =
                todayFollowUps;

            ViewBag.OverdueFollowUps =
                overdueFollowUps;

            ViewBag.Interested =
                interested;

            ViewBag.Offers =
                offers;

            ViewBag.ConvertedThisMonth =
                convertedThisMonth;

            return View(prospects);
        }


        // --------------------------------------------------
        // DETAY
        // --------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var prospect = await _context.Prospects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (prospect == null)
                return NotFound();

            var interactions =
                await _context.ProspectInteractions
                    .AsNoTracking()
                    .Where(i => i.ProspectId == id)
                    .OrderByDescending(i => i.InteractionDate)
                    .ToListAsync();

            ViewBag.Interactions =
                interactions;

            ViewBag.NextFollowUpDate =
                interactions
                    .Where(x => x.NextFollowUpDate.HasValue)
                    .OrderByDescending(x => x.InteractionDate)
                    .Select(x => x.NextFollowUpDate)
                    .FirstOrDefault();

            return View(prospect);
        }


        // --------------------------------------------------
        // DÜZENLE
        // --------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var prospect =
                await _context.Prospects
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == id);

            if (prospect == null)
                return NotFound();

            return View(prospect);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Prospect prospect)
        {
            if (id != prospect.Id)
                return NotFound();

            if (!ModelState.IsValid)
                return View(prospect);

            var existingProspect =
                await _context.Prospects
                    .FirstOrDefaultAsync(p => p.Id == id);

            if (existingProspect == null)
                return NotFound();

            existingProspect.BusinessName =
                prospect.BusinessName;

            existingProspect.Category =
                prospect.Category;

            existingProspect.City =
                prospect.City;

            existingProspect.District =
                prospect.District;

            existingProspect.Phone =
                prospect.Phone;

            existingProspect.WhatsApp =
                prospect.WhatsApp;

            existingProspect.Status =
                prospect.Status;

            existingProspect.ResponsiblePerson =
                prospect.ResponsiblePerson;

            existingProspect.Address =
                prospect.Address;

            existingProspect.Notes =
                prospect.Notes;

            existingProspect.UpdatedAt =
                DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Details),
                new { id = existingProspect.Id });
        }


        // --------------------------------------------------
        // GÖRÜŞME EKLE
        // --------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> AddInteraction(int id)
        {
            var prospect =
                await _context.Prospects
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == id);

            if (prospect == null)
                return NotFound();

            ViewBag.Prospect =
                prospect;

            return View(
                new ProspectInteraction
                {
                    ProspectId =
                        prospect.Id,

                    InteractionDate =
                        DateTime.Now
                });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddInteraction(
            ProspectInteraction interaction)
        {
            var prospect =
                await _context.Prospects
                    .FirstOrDefaultAsync(
                        p => p.Id == interaction.ProspectId);

            if (prospect == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Prospect =
                    prospect;

                return View(interaction);
            }

            interaction.Id = 0;
            interaction.CreatedAt = DateTime.Now;

            _context.ProspectInteractions.Add(interaction);

            if (!prospect.LastContactDate.HasValue ||
                interaction.InteractionDate >
                prospect.LastContactDate.Value)
            {
                prospect.LastContactDate =
                    interaction.InteractionDate;
            }

            // Görüşme sonucuna göre satış aşamasını
            // mümkün olduğunca otomatik ilerlet.
            var result =
                interaction.Result?.Trim();

            if (!string.IsNullOrWhiteSpace(result))
            {
                if (result.Contains(
                    "teklif",
                    StringComparison.OrdinalIgnoreCase))
                {
                    prospect.Status =
                        "Teklif Gönderildi";
                }
                else if (
                    result.Contains(
                        "ilgilen",
                        StringComparison.OrdinalIgnoreCase))
                {
                    prospect.Status =
                        "İlgileniyor";
                }
                else if (
                    result.Contains(
                        "olumsuz",
                        StringComparison.OrdinalIgnoreCase))
                {
                    prospect.Status =
                        "Olumsuz";
                }
                else if (
                    prospect.Status == "Yeni" ||
                    prospect.Status == "Aranacak")
                {
                    prospect.Status =
                        "Arandı";
                }
            }

            prospect.UpdatedAt =
                DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Details),
                new { id = prospect.Id });
        }


        // --------------------------------------------------
        // GÖRÜŞME SİL
        // --------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteInteraction(int id)
        {
            var interaction =
                await _context.ProspectInteractions
                    .FirstOrDefaultAsync(i => i.Id == id);

            if (interaction == null)
                return NotFound();

            var prospectId =
                interaction.ProspectId;

            _context.ProspectInteractions.Remove(
                interaction);

            await _context.SaveChangesAsync();

            var latestInteractionDate =
                await _context.ProspectInteractions
                    .Where(i =>
                        i.ProspectId == prospectId)
                    .MaxAsync(i =>
                        (DateTime?)i.InteractionDate);

            var prospect =
                await _context.Prospects
                    .FirstOrDefaultAsync(
                        p => p.Id == prospectId);

            if (prospect != null)
            {
                prospect.LastContactDate =
                    latestInteractionDate;

                prospect.UpdatedAt =
                    DateTime.Now;

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                nameof(Details),
                new { id = prospectId });
        }


        // --------------------------------------------------
        // MÜŞTERİYE DÖNÜŞTÜR
        // --------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertToCustomer(int id)
        {
            var prospect =
                await _context.Prospects
                    .FirstOrDefaultAsync(
                        p => p.Id == id);

            if (prospect == null)
                return NotFound();

            var existingCustomer =
                await _context.Customers
                    .FirstOrDefaultAsync(c =>
                        c.ProspectId == prospect.Id);

            if (existingCustomer != null)
            {
                return RedirectToAction(
                    "Details",
                    "Customers",
                    new { id = existingCustomer.Id });
            }

            var customer =
                new Customer
                {
                    ProspectId =
                        prospect.Id,

                    BusinessName =
                        prospect.BusinessName,

                    Category =
                        prospect.Category,

                    City =
                        prospect.City,

                    District =
                        prospect.District,

                    Phone =
                        prospect.Phone,

                    WhatsApp =
                        prospect.WhatsApp,

                    ResponsiblePerson =
                        prospect.ResponsiblePerson,

                    Address =
                        prospect.Address,

                    Notes =
                        prospect.Notes,

                    Status =
                        "Aktif",

                    ProspectCreatedAt =
                        prospect.CreatedAt,

                    ConvertedAt =
                        DateTime.Now,

                    LastContactDate =
                        prospect.LastContactDate,

                    UpdatedAt =
                        DateTime.Now,

                    Source =
                        "CRM"
                };

            _context.Customers.Add(customer);

            prospect.Status =
                "Müşteri Oldu";

            prospect.UpdatedAt =
                DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                "Details",
                "Customers",
                new { id = customer.Id });
        }


        // --------------------------------------------------
        // YENİ POTANSİYEL MÜŞTERİ
        // --------------------------------------------------

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Prospect prospect)
        {
            if (!ModelState.IsValid)
                return View(prospect);

            prospect.CreatedAt =
                DateTime.Now;

            prospect.UpdatedAt =
                null;

            if (string.IsNullOrWhiteSpace(prospect.Status))
            {
                prospect.Status =
                    "Yeni";
            }

            _context.Prospects.Add(prospect);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
