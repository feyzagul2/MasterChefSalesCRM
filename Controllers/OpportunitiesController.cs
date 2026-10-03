using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers;

public class OpportunitiesController : Controller
{
    private readonly ApplicationDbContext _context;

    public OpportunitiesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // --------------------------------------------------
    // SATIŞ FIRSATLARI
    // --------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        List<Opportunity> opportunities = await _context.Opportunities
            .AsNoTracking()
            .OrderBy(o =>
                o.Stage == "Siparişe Hazır" ? 0 :
                o.Stage == "Numune İstiyor" ? 1 :
                o.Stage == "Teklif İstiyor" ? 2 :
                o.Stage == "Fiyat İstiyor" ? 3 :
                o.Stage == "İlgileniyor" ? 4 : 5)
            .ThenByDescending(o => o.UpdatedAt ?? o.CreatedAt)
            .ToListAsync();

       ViewBag.ActiveCount = opportunities.Count(o =>
    o.Stage != "Sipariş Verdi" &&
    o.Stage != "İlgilenmiyor");

        ViewBag.QuoteCount = opportunities.Count(o =>
            o.Stage == "Teklif İstiyor");

        ViewBag.SampleCount = opportunities.Count(o =>
            o.Stage == "Numune İstiyor");

        ViewBag.ReadyToOrderCount = opportunities.Count(o =>
            o.Stage == "Siparişe Hazır");

        ViewBag.TotalEstimatedAmount = opportunities
    .Where(o =>
        o.Stage != "Sipariş Verdi" &&
        o.Stage != "İlgilenmiyor")
    .Sum(o => o.EstimatedAmount ?? 0);

        return View(opportunities);
    }


    // --------------------------------------------------
    // YENİ SATIŞ FIRSATI
    // --------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        List<int> prospectIdsWithActiveOpportunity =
            await _context.Opportunities
                .AsNoTracking()
                .Where(o =>
                    o.ProspectId.HasValue &&
                    o.Stage != "Sipariş Verdi")
                .Select(o => o.ProspectId!.Value)
                .Distinct()
                .ToListAsync();

        List<Prospect> prospects =
            await _context.Prospects
                .AsNoTracking()
                .Where(p =>
                    p.Status != "Müşteri Oldu" &&
                    p.Status != "İlgilenmiyor" &&
                    !prospectIdsWithActiveOpportunity.Contains(p.Id))
                .OrderBy(p => p.BusinessName)
                .ToListAsync();

        ViewBag.Prospects = prospects;

        return View(new Opportunity());
    }


    // --------------------------------------------------
    // YENİ SATIŞ FIRSATI KAYDET
    // --------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int prospectId,
        string stage,
        decimal? estimatedAmount,
        string? nextAction,
        DateTime? nextActionDate,
        string? responsiblePerson,
        string? notes)
    {
        string[] allowedStages =
        {
            "İlgileniyor",
            "Fiyat İstiyor",
            "Teklif İstiyor",
            "Numune İstiyor",
            "Siparişe Hazır"
        };

        if (string.IsNullOrWhiteSpace(stage) ||
            !allowedStages.Contains(stage))
        {
            return BadRequest(
                "Geçerli bir satış aşaması seçilmedi.");
        }

        Prospect? prospect = await _context.Prospects
            .FirstOrDefaultAsync(p => p.Id == prospectId);

        if (prospect == null)
        {
            return BadRequest(
                "Geçerli bir potansiyel müşteri seçilmedi.");
        }

        if (prospect.Status == "Müşteri Oldu" ||
            prospect.Status == "İlgilenmiyor")
        {
            return BadRequest(
                "Bu kayıt için yeni satış fırsatı oluşturulamaz.");
        }

        bool activeOpportunityExists =
            await _context.Opportunities
                .AnyAsync(o =>
                    o.ProspectId == prospect.Id &&
                    o.Stage != "Sipariş Verdi");

        if (activeOpportunityExists)
        {
            return BadRequest(
                "Bu işletmenin zaten aktif bir satış fırsatı bulunuyor.");
        }

        if (estimatedAmount.HasValue &&
            estimatedAmount.Value < 0)
        {
            return BadRequest(
                "Potansiyel satış tutarı negatif olamaz.");
        }

        Opportunity opportunity = new Opportunity
        {
            ProspectId = prospect.Id,

            BusinessName = prospect.BusinessName,
            Category = prospect.Category,
            City = prospect.City,
            District = prospect.District,
            Phone = prospect.Phone,

            Stage = stage,
            EstimatedAmount = estimatedAmount,

            NextAction =
                string.IsNullOrWhiteSpace(nextAction)
                    ? null
                    : nextAction.Trim(),

            NextActionDate = nextActionDate,

            ResponsiblePerson =
                string.IsNullOrWhiteSpace(responsiblePerson)
                    ? prospect.ResponsiblePerson
                    : responsiblePerson.Trim(),

            Notes =
                string.IsNullOrWhiteSpace(notes)
                    ? null
                    : notes.Trim(),

            CreatedAt = DateTime.Now
        };

        _context.Opportunities.Add(opportunity);

        await _context.SaveChangesAsync();

        TempData["OpportunityMessage"] =
            "Yeni satış fırsatı oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }


    // --------------------------------------------------
    // SATIŞ FIRSATI DÜZENLE
    // --------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Opportunity? opportunity = await _context.Opportunities
            .FirstOrDefaultAsync(o => o.Id == id);

        if (opportunity == null)
        {
            return NotFound();
        }

        return View(opportunity);
    }


    // --------------------------------------------------
    // SATIŞ FIRSATI GÜNCELLE
    // --------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Opportunity model)
    {
        Opportunity? opportunity = await _context.Opportunities
            .FirstOrDefaultAsync(o => o.Id == model.Id);

        if (opportunity == null)
        {
            return NotFound();
        }

        string[] allowedStages =
        {
            "İlgileniyor",
            "Fiyat İstiyor",
            "Teklif İstiyor",
            "Numune İstiyor",
            "Siparişe Hazır"
        };

        if (string.IsNullOrWhiteSpace(model.Stage) ||
            !allowedStages.Contains(model.Stage))
        {
            return BadRequest(
                "Geçerli bir satış aşaması seçilmedi.");
        }

        if (model.EstimatedAmount.HasValue &&
            model.EstimatedAmount.Value < 0)
        {
            return BadRequest(
                "Potansiyel satış tutarı negatif olamaz.");
        }

        opportunity.Stage = model.Stage;
        opportunity.EstimatedAmount = model.EstimatedAmount;

        opportunity.NextAction =
            string.IsNullOrWhiteSpace(model.NextAction)
                ? null
                : model.NextAction.Trim();

        opportunity.NextActionDate = model.NextActionDate;

        opportunity.ResponsiblePerson =
            string.IsNullOrWhiteSpace(model.ResponsiblePerson)
                ? null
                : model.ResponsiblePerson.Trim();

        opportunity.Notes =
            string.IsNullOrWhiteSpace(model.Notes)
                ? null
                : model.Notes.Trim();

        // Eski kapatma mantığı artık kullanılmıyor.
        opportunity.LostReason = null;
        opportunity.ClosedAt = null;

        opportunity.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        TempData["OpportunityMessage"] =
            "Satış fırsatı güncellendi.";

        return RedirectToAction(nameof(Index));
    }
    // --------------------------------------------------
// FIRSATTAN SİPARİŞ OLUŞTUR
// --------------------------------------------------

[HttpGet]
public async Task<IActionResult> CreateOrder(int id)
{
    Opportunity? opportunity = await _context.Opportunities
        .FirstOrDefaultAsync(o => o.Id == id);

    if (opportunity == null)
    {
        return NotFound();
    }

    if (opportunity.Stage != "Siparişe Hazır")
    {
        return BadRequest(
            "Yalnızca siparişe hazır fırsatlar siparişe dönüştürülebilir.");
    }

    Customer? customer = null;

    // Fırsat daha önce müşteriye bağlandıysa
    if (opportunity.CustomerId.HasValue)
    {
        customer = await _context.Customers
            .FirstOrDefaultAsync(c =>
                c.Id == opportunity.CustomerId.Value);
    }

    // Prospect daha önce müşteriye dönüştürüldüyse
    if (customer == null && opportunity.ProspectId.HasValue)
    {
        customer = await _context.Customers
            .FirstOrDefaultAsync(c =>
                c.ProspectId == opportunity.ProspectId.Value);
    }

    // Henüz müşteri değilse oluştur
    if (customer == null && opportunity.ProspectId.HasValue)
    {
        Prospect? prospect = await _context.Prospects
            .FirstOrDefaultAsync(p =>
                p.Id == opportunity.ProspectId.Value);

        if (prospect == null)
        {
            return BadRequest(
                "Fırsata bağlı potansiyel müşteri bulunamadı.");
        }

        customer = new Customer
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
            ConvertedAt = DateTime.Now
        };

        _context.Customers.Add(customer);

        prospect.Status = "Müşteri Oldu";

        await _context.SaveChangesAsync();
    }

    if (customer == null)
    {
        return BadRequest(
            "Sipariş için müşteri oluşturulamadı.");
    }

    opportunity.CustomerId = customer.Id;
    opportunity.UpdatedAt = DateTime.Now;

    await _context.SaveChangesAsync();

    return RedirectToAction(
        "Create",
        "Orders",
        new
        {
            customerId = customer.Id,
            opportunityId = opportunity.Id
        });
}
}