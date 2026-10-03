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


       public async Task<IActionResult> Index()
{
    List<Prospect> prospects = await _context.Prospects
        .AsNoTracking()
        .Where(p => p.Status != "Müşteri Oldu")
        .OrderByDescending(p => p.CreatedAt)
        .ToListAsync();

    return View(prospects);
}

// POTANSİYEL MÜŞTERİ DETAYI
[HttpGet]
public async Task<IActionResult> Details(int id)
{
    Prospect? prospect = await _context.Prospects
        .AsNoTracking()
        .FirstOrDefaultAsync(p => p.Id == id);

    if (prospect == null)
    {
        return NotFound();
    }

    List<ProspectInteraction> interactions =
        await _context.ProspectInteractions
            .AsNoTracking()
            .Where(i => i.ProspectId == id)
            .OrderByDescending(i => i.InteractionDate)
            .ToListAsync();

    ViewBag.Interactions = interactions;

    return View(prospect);
}


        // POTANSİYEL MÜŞTERİ DÜZENLEME FORMU
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            Prospect? prospect = await _context.Prospects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (prospect == null)
            {
                return NotFound();
            }

            return View(prospect);
        }


        // POTANSİYEL MÜŞTERİ DEĞİŞİKLİKLERİNİ KAYDET
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Prospect prospect)
        {
            if (id != prospect.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(prospect);
            }

            Prospect? existingProspect = await _context.Prospects
                .FirstOrDefaultAsync(p => p.Id == id);

            if (existingProspect == null)
            {
                return NotFound();
            }

            existingProspect.BusinessName = prospect.BusinessName;
            existingProspect.Category = prospect.Category;
            existingProspect.City = prospect.City;
            existingProspect.District = prospect.District;
            existingProspect.Phone = prospect.Phone;
            existingProspect.WhatsApp = prospect.WhatsApp;
            existingProspect.Status = prospect.Status;
            existingProspect.ResponsiblePerson = prospect.ResponsiblePerson;
            existingProspect.Address = prospect.Address;
            existingProspect.Notes = prospect.Notes;

            existingProspect.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Details),
                new { id = existingProspect.Id }
            );
        }
        // POTANSİYEL MÜŞTERİYE GÖRÜŞME EKLEME FORMU
[HttpGet]
public async Task<IActionResult> AddInteraction(int id)
{
    Prospect? prospect = await _context.Prospects
        .AsNoTracking()
        .FirstOrDefaultAsync(p => p.Id == id);

    if (prospect == null)
    {
        return NotFound();
    }

    ViewBag.Prospect = prospect;

    ProspectInteraction interaction = new ProspectInteraction
    {
        ProspectId = prospect.Id,
        InteractionDate = DateTime.Now
    };

    return View(interaction);
}// POTANSİYEL MÜŞTERİ GÖRÜŞMESİNİ KAYDET
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AddInteraction(ProspectInteraction interaction)
{
    Prospect? prospect = await _context.Prospects
        .FirstOrDefaultAsync(p => p.Id == interaction.ProspectId);

    if (prospect == null)
    {
        return NotFound();
    }

    if (!ModelState.IsValid)
    {
        ViewBag.Prospect = prospect;
        return View(interaction);
    }

    // Yeni görüşmenin ID'sini SQLite otomatik oluştursun
    interaction.Id = 0;

    interaction.CreatedAt = DateTime.Now;

    _context.ProspectInteractions.Add(interaction);

    // Sadece daha yeni bir görüşmeyse Son Görüşme tarihini güncelle
    if (!prospect.LastContactDate.HasValue ||
        interaction.InteractionDate > prospect.LastContactDate.Value)
    {
        prospect.LastContactDate = interaction.InteractionDate;
    }

    prospect.UpdatedAt = DateTime.Now;

    await _context.SaveChangesAsync();

    return RedirectToAction(
        nameof(Details),
        new { id = prospect.Id }
    );
}
// GÖRÜŞME KAYDINI SİL
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteInteraction(int id)
{
    ProspectInteraction? interaction = await _context.ProspectInteractions
        .FirstOrDefaultAsync(i => i.Id == id);

    if (interaction == null)
    {
        return NotFound();
    }

    int prospectId = interaction.ProspectId;

    _context.ProspectInteractions.Remove(interaction);

    await _context.SaveChangesAsync();

    // Kalan görüşmeler içindeki en son görüşme tarihini bul
    DateTime? latestInteractionDate = await _context.ProspectInteractions
        .Where(i => i.ProspectId == prospectId)
        .MaxAsync(i => (DateTime?)i.InteractionDate);

    // Potansiyel müşterinin Son Görüşme bilgisini güncelle
    Prospect? prospect = await _context.Prospects
        .FirstOrDefaultAsync(p => p.Id == prospectId);

    if (prospect != null)
    {
        prospect.LastContactDate = latestInteractionDate;
        prospect.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();
    }

    return RedirectToAction(
        nameof(Details),
        new { id = prospectId }
    );
}// POTANSİYEL MÜŞTERİYİ MÜŞTERİYE DÖNÜŞTÜR
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> ConvertToCustomer(int id)
{
    Prospect? prospect = await _context.Prospects
        .FirstOrDefaultAsync(p => p.Id == id);

    if (prospect == null)
    {
        return NotFound();
    }

    // Aynı potansiyel müşteri daha önce müşteriye dönüştürüldü mü?
    bool alreadyConverted = await _context.Customers
        .AnyAsync(c => c.ProspectId == prospect.Id);

    if (alreadyConverted)
    {
        return RedirectToAction(
            nameof(Details),
            new { id = prospect.Id }
        );
    }

    Customer customer = new Customer
    {
        ProspectId = prospect.Id,

        BusinessName = prospect.BusinessName,
        Category = prospect.Category,
        City = prospect.City,
        District = prospect.District,
        Phone = prospect.Phone,
        WhatsApp = prospect.WhatsApp,
        ResponsiblePerson = prospect.ResponsiblePerson,
        Address = prospect.Address,
        Notes = prospect.Notes,

        Status = "Aktif",

        ProspectCreatedAt = prospect.CreatedAt,
        ConvertedAt = DateTime.Now,
        LastContactDate = prospect.LastContactDate,
        UpdatedAt = DateTime.Now
    };

    _context.Customers.Add(customer);

    // Potansiyel müşteri kaydını silmiyoruz.
    // Böylece görüşme geçmişi ve ilk satış süreci korunuyor.
    prospect.Status = "Müşteri Oldu";
    prospect.UpdatedAt = DateTime.Now;

    await _context.SaveChangesAsync();

    return RedirectToAction(
        nameof(Details),
        new { id = prospect.Id }
    );
}

        // YENİ POTANSİYEL MÜŞTERİ FORMU
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }


        // YENİ POTANSİYEL MÜŞTERİYİ KAYDET
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Prospect prospect)
        {
            if (!ModelState.IsValid)
            {
                return View(prospect);
            }

            prospect.CreatedAt = DateTime.Now;
            prospect.UpdatedAt = null;

            if (string.IsNullOrWhiteSpace(prospect.Status))
            {
                prospect.Status = "Yeni";
            }

            _context.Prospects.Add(prospect);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}