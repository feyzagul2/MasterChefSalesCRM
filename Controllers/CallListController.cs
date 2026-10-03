using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers
{
    public class CallListController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CallListController(ApplicationDbContext context)
        {
            _context = context;
        }

        // --------------------------------------------------
        // AKILLI ARAMA MERKEZİ
        // --------------------------------------------------
        [HttpGet]
public async Task<IActionResult> Index()
{
    DateTime now = DateTime.Now;
    DateTime today = now.Date;
    DateTime tomorrow = today.AddDays(1);

    // Müşteri olmuş ve ilgilenmeyen kayıtlar
    // normal arama havuzuna alınmaz.
    List<Prospect> allProspects = await _context.Prospects
        .AsNoTracking()
        .Where(p =>
            p.Status != "Müşteri Oldu" &&
            p.Status != "İlgilenmiyor")
        .ToListAsync();

    // Her potansiyel müşterinin en son görüşmesini al.
    List<ProspectInteraction> allInteractions =
        await _context.ProspectInteractions
            .AsNoTracking()
            .OrderByDescending(i => i.InteractionDate)
            .ToListAsync();

    Dictionary<int, ProspectInteraction> latestInteractions =
        allInteractions
            .GroupBy(i => i.ProspectId)
            .ToDictionary(
                g => g.Key,
                g => g.First()
            );

    // Normal arama havuzu:
    // Geleceğe tekrar arama verilmiş kayıtlar şimdilik gizlenir.
    List<Prospect> prospects =
        allProspects
            .Where(p =>
            {
                if (!latestInteractions.TryGetValue(
                        p.Id,
                        out ProspectInteraction? latest))
                {
                    return true;
                }

                if (latest.NextFollowUpDate.HasValue &&
                    latest.NextFollowUpDate.Value > now)
                {
                    return false;
                }

                return true;
            })
            .OrderBy(p =>
{
    if (latestInteractions.TryGetValue(
            p.Id,
            out ProspectInteraction? latest) &&
        latest.NextFollowUpDate.HasValue &&
        latest.NextFollowUpDate.Value <= now)
    {
        return 0;
    }

    return 1;
})
.ThenBy(p =>
{
    if (latestInteractions.TryGetValue(
            p.Id,
            out ProspectInteraction? latest) &&
        latest.NextFollowUpDate.HasValue)
    {
        return latest.NextFollowUpDate.Value;
    }

    return DateTime.MaxValue;
})
            .ThenBy(p => p.LastContactDate.HasValue)
            .ThenBy(p => p.LastContactDate)
            .ThenBy(p => p.CreatedAt)
                    .ToList();
            // Bugün gerçekten telefonla görüşülen işletmeler.
            int calledToday =
                allInteractions
                    .Where(i =>
                    i.InteractionType == "Telefon" &&
                    i.InteractionDate >= today &&
                    i.InteractionDate < tomorrow)
                    .Select(i => i.ProspectId)
                    .Distinct()
                    .Count();

    // Yalnızca EN SON görüşmesindeki takip zamanı gelmiş olanlar.
    int dueFollowUps =
        latestInteractions
            .Values
            .Where(i =>
                i.NextFollowUpDate.HasValue &&
                i.NextFollowUpDate.Value <= now)
            .Select(i => i.ProspectId)
            .Distinct()
            .Count();

    ViewBag.TotalProspects = prospects.Count;
    ViewBag.CalledToday = calledToday;
    ViewBag.DueFollowUps = dueFollowUps;

    return View(prospects);
}


        // --------------------------------------------------
        // ARAMAYA BAŞLA
        // --------------------------------------------------

        [HttpGet]
public async Task<IActionResult> Start(int? prospectId)
{
    DateTime now = DateTime.Now;

    // Bildirimden belirli bir işletme geldiyse
    // doğrudan o işletmenin arama ekranını aç.
    if (prospectId.HasValue)
    {
        Prospect? selectedProspect = await _context.Prospects
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == prospectId.Value &&
                p.Status != "Müşteri Oldu" &&
                p.Status != "İlgilenmiyor");

        if (selectedProspect != null)
        {
            List<ProspectInteraction> selectedInteractions =
                await _context.ProspectInteractions
                    .AsNoTracking()
                    .Where(i => i.ProspectId == selectedProspect.Id)
                    .OrderByDescending(i => i.InteractionDate)
                    .ToListAsync();

            ViewBag.Interactions = selectedInteractions;

            return View(selectedProspect);
        }
    }

    int? dueProspectId = await _context.ProspectInteractions
        .AsNoTracking()
        .Where(i =>
            i.NextFollowUpDate.HasValue &&
            i.NextFollowUpDate.Value <= now)
        .OrderBy(i => i.NextFollowUpDate)
        .Select(i => (int?)i.ProspectId)
        .FirstOrDefaultAsync();

            Prospect? prospect = null;

            if (dueProspectId.HasValue)
            {
                prospect = await _context.Prospects
                    .AsNoTracking()
                   .FirstOrDefaultAsync(p =>
                    p.Id == dueProspectId.Value &&
                    p.Status != "Müşteri Oldu" &&
                    p.Status != "İlgilenmiyor");
            }

            if (prospect == null)
            {
                prospect = await _context.Prospects
                    .AsNoTracking()
                    .Where(p =>
                    p.Status != "Müşteri Oldu" &&
                    p.Status != "İlgilenmiyor")
                    .OrderBy(p => p.LastContactDate.HasValue)
                    .ThenBy(p => p.LastContactDate)
                    .ThenBy(p => p.CreatedAt)
                    .FirstOrDefaultAsync();
            }

            if (prospect == null)
            {
                TempData["CallListMessage"] =
                    "Aranabilecek potansiyel müşteri bulunmuyor.";

                return RedirectToAction(nameof(Index));
            }

            List<ProspectInteraction> interactions =
                await _context.ProspectInteractions
                    .AsNoTracking()
                    .Where(i => i.ProspectId == prospect.Id)
                    .OrderByDescending(i => i.InteractionDate)
                    .ToListAsync();

            ViewBag.Interactions = interactions;

            return View(prospect);
        }

        // --------------------------------------------------
        // GÖRÜŞME GEÇMİŞİ
        // --------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> GetInteractionHistory(int prospectId)
        {
            bool prospectExists = await _context.Prospects
                .AsNoTracking()
                .AnyAsync(p => p.Id == prospectId);

            if (!prospectExists)
            {
                return NotFound();
            }

            var interactions = await _context.ProspectInteractions
                .AsNoTracking()
                .Where(i => i.ProspectId == prospectId)
                .OrderByDescending(i => i.InteractionDate)
                .Select(i => new
                {
                    interactionDate = i.InteractionDate,
                    interactionType = i.InteractionType,
                    result = i.Result,
                    notes = i.Notes,
                    nextFollowUpDate = i.NextFollowUpDate,
                    responsiblePerson = i.ResponsiblePerson
                })
                .ToListAsync();

            return Json(interactions);
        }

        // --------------------------------------------------
        // GÖRÜŞME SONUCUNU KAYDET
        // --------------------------------------------------

       [HttpPost]
        [ValidateAntiForgeryToken]
        
        public async Task<IActionResult> SaveCallResult(
            int prospectId,
            string result,
            string? notes,
            DateTime? nextFollowUpDate)
        {
            Prospect? prospect = await _context.Prospects
                .FirstOrDefaultAsync(p => p.Id == prospectId);

            if (prospect == null)
            {
                return NotFound();
            }

            if (prospect.Status == "Müşteri Oldu")
            {
                return BadRequest("Bu kayıt artık müşteridir.");
            }

            string[] allowedResults =
            {
                "Ulaşamadım",
                "Tekrar Ara",
                "İlgileniyor",
                "Fiyat İstiyor",
                "Teklif İstiyor",
                "Numune İstiyor",
                "Siparişe Hazır",
                "İlgilenmiyor"
            };

            if (string.IsNullOrWhiteSpace(result) ||
                !allowedResults.Contains(result))
            {
                return BadRequest(
                    "Geçerli bir görüşme sonucu seçilmedi."
                );
            }

        // Tekrar Ara seçildiyse tarih zorunlu.
        if (result == "Tekrar Ara")
        {
            if (!nextFollowUpDate.HasValue)
            {
                return BadRequest(
                    "Tekrar Ara seçildiğinde tarih ve saat belirlenmelidir."
                );
            }

            // Geçmiş bir tarihe takip oluşturulmasını engelle.
            if (nextFollowUpDate.Value <= DateTime.Now)
            {
                return BadRequest(
                    "Tekrar arama tarihi gelecekte olmalıdır."
                );
            }
        }

    ProspectInteraction interaction =
        new ProspectInteraction
        {
            ProspectId = prospect.Id,
            InteractionDate = DateTime.Now,
            InteractionType = "Telefon",
            Result = result,

            ResponsiblePerson =
                prospect.ResponsiblePerson,

            Notes =
                string.IsNullOrWhiteSpace(notes)
                    ? null
                    : notes.Trim(),

            NextFollowUpDate =
                result == "Tekrar Ara"
                    ? nextFollowUpDate
                    : null,

            CreatedAt = DateTime.Now
        };

    _context.ProspectInteractions.Add(interaction);

    prospect.LastContactDate =
        interaction.InteractionDate;

    prospect.Status = result;
    prospect.UpdatedAt = DateTime.Now;
    // --------------------------------------------------
// SATIŞ FIRSATI OLUŞTUR / GÜNCELLE
// --------------------------------------------------

string[] opportunityResults =
{
    "İlgileniyor",
    "Fiyat İstiyor",
    "Teklif İstiyor",
    "Numune İstiyor",
    "Siparişe Hazır"
};

if (opportunityResults.Contains(result))
{
   Opportunity? opportunity =
    await _context.Opportunities
        .FirstOrDefaultAsync(o =>
            o.ProspectId == prospect.Id &&
            o.Stage != "Sipariş Verdi" &&
            o.Stage != "İlgilenmiyor");

    if (opportunity == null)
    {
        opportunity = new Opportunity
        {
            ProspectId = prospect.Id,
            BusinessName = prospect.BusinessName,
            Category = prospect.Category,
            City = prospect.City,
            District = prospect.District,
            Phone = prospect.Phone,
            Stage = result,
            ResponsiblePerson = prospect.ResponsiblePerson,
            CreatedAt = DateTime.Now
        };

        _context.Opportunities.Add(opportunity);
    }
    else
    {
        opportunity.BusinessName = prospect.BusinessName;
        opportunity.Category = prospect.Category;
        opportunity.City = prospect.City;
        opportunity.District = prospect.District;
        opportunity.Phone = prospect.Phone;
        opportunity.Stage = result;
        opportunity.ResponsiblePerson = prospect.ResponsiblePerson;
        opportunity.UpdatedAt = DateTime.Now;
    }
}
// --------------------------------------------------
// İLGİLENMİYORSA AKTİF FIRSATI KAPAT
// --------------------------------------------------

if (result == "İlgilenmiyor")
{
    Opportunity? activeOpportunity =
        await _context.Opportunities
            .FirstOrDefaultAsync(o =>
                o.ProspectId == prospect.Id &&
                o.Stage != "Sipariş Verdi" &&
                o.Stage != "İlgilenmiyor");

    if (activeOpportunity != null)
    {
        activeOpportunity.Stage = "İlgilenmiyor";
        activeOpportunity.ClosedAt = DateTime.Now;
        activeOpportunity.UpdatedAt = DateTime.Now;
    }
}
   await _context.SaveChangesAsync();

TempData["CallListMessage"] =
    "Görüşme sonucu kaydedildi.";

// Görüşmesi yeni kaydedilen işletme dışındaki
// sıradaki uygun potansiyel müşteriyi bul.
DateTime now = DateTime.Now;

// --------------------------------------------------
// AKILLI SONRAKİ İŞLETME SEÇİMİ
// --------------------------------------------------

List<Prospect> nextCandidates =
    await _context.Prospects
        .AsNoTracking()
        .Where(p =>
            p.Id != prospect.Id &&
            p.Status != "Müşteri Oldu" &&
            p.Status != "İlgilenmiyor")
        .ToListAsync();

List<int> nextCandidateIds =
    nextCandidates
        .Select(p => p.Id)
        .ToList();

List<ProspectInteraction> candidateInteractions =
    await _context.ProspectInteractions
        .AsNoTracking()
        .Where(i => nextCandidateIds.Contains(i.ProspectId))
        .OrderByDescending(i => i.InteractionDate)
        .ToListAsync();

Dictionary<int, ProspectInteraction> latestCandidateInteractions =
    candidateInteractions
        .GroupBy(i => i.ProspectId)
        .ToDictionary(
            g => g.Key,
            g => g.First()
        );

// Gelecekte tekrar aranması planlanan işletmeleri
// şimdilik sıradaki aramaya alma.
List<Prospect> eligibleCandidates =
    nextCandidates
        .Where(p =>
        {
            if (!latestCandidateInteractions.TryGetValue(
                    p.Id,
                    out ProspectInteraction? latest))
            {
                return true;
            }

            return !latest.NextFollowUpDate.HasValue ||
                   latest.NextFollowUpDate.Value <= now;
        })
        .ToList();

// Takip zamanı gelmiş işletmeler önce.
// Sonra normal arama sırası.
Prospect? nextProspect =
    eligibleCandidates
        .OrderBy(p =>
        {
            if (latestCandidateInteractions.TryGetValue(
                    p.Id,
                    out ProspectInteraction? latest) &&
                latest.NextFollowUpDate.HasValue &&
                latest.NextFollowUpDate.Value <= now)
            {
                return 0;
            }

            return 1;
        })
        .ThenBy(p =>
        {
            if (latestCandidateInteractions.TryGetValue(
                    p.Id,
                    out ProspectInteraction? latest) &&
                latest.NextFollowUpDate.HasValue)
            {
                return latest.NextFollowUpDate.Value;
            }

            return DateTime.MaxValue;
        })
        .ThenBy(p => p.LastContactDate.HasValue)
        .ThenBy(p => p.LastContactDate)
        .ThenBy(p => p.CreatedAt)
        .FirstOrDefault();
if (nextProspect != null)
{
    return RedirectToAction(
        nameof(Index),
        new { openProspectId = nextProspect.Id }
    );
}

// Aranabilecek başka işletme yoksa
// az önce görüşülen işletmenin panelini tekrar aç.
TempData["CallListMessage"] =
    "Görüşme kaydedildi. Arama havuzunda sıradaki başka işletme bulunmuyor.";

return RedirectToAction(
    nameof(Index),
    new { openProspectId = prospect.Id }
);
    }
[HttpGet]
public async Task<IActionResult> GetNotifications()
{
    DateTime now = DateTime.Now;

    // 30 dakika içinde zamanı gelecek takipleri de bildir.
    DateTime upcomingLimit = now.AddMinutes(30);

    List<ProspectInteraction> interactions =
        await _context.ProspectInteractions
            .AsNoTracking()
            .Include(i => i.Prospect)
            .Where(i =>
                i.NextFollowUpDate.HasValue &&
                i.NextFollowUpDate.Value <= upcomingLimit &&
                i.Prospect != null &&
                i.Prospect.Status != "Müşteri Oldu" &&
                i.Prospect.Status != "İlgilenmiyor")
            .OrderBy(i => i.NextFollowUpDate)
            .ToListAsync();

    // Her işletmenin yalnızca en son görüşmesini dikkate al.
    var notifications = interactions
        .GroupBy(i => i.ProspectId)
        .Select(g => g
            .OrderByDescending(i => i.InteractionDate)
            .First())
        .Where(i =>
            i.NextFollowUpDate.HasValue &&
            i.NextFollowUpDate.Value <= upcomingLimit)
        .OrderBy(i => i.NextFollowUpDate)
        .Select(i => new
        {
            prospectId = i.ProspectId,

            businessName =
                i.Prospect != null
                    ? i.Prospect.BusinessName
                    : "İşletme",

            followUpDate = i.NextFollowUpDate,

            isOverdue =
                i.NextFollowUpDate.HasValue &&
                i.NextFollowUpDate.Value < now,

            minutesRemaining =
                i.NextFollowUpDate.HasValue
                    ? (int)Math.Ceiling(
                        (i.NextFollowUpDate.Value - now).TotalMinutes)
                    : 0
        })
        .ToList();

    return Json(notifications);
}
}
    }
