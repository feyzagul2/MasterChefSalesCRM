using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using MasterChefSalesCRM.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace MasterChefSalesCRM.Controllers;

public class DataCollectionController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly OpenStreetMapBusinessService _osmService;

    public DataCollectionController(
        ApplicationDbContext context,
        OpenStreetMapBusinessService osmService)
    {
        _context = context;
        _osmService = osmService;
    }

    // --------------------------------------------------
    // VERİ HAVUZU
    // --------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var businesses =
            await _context.Businesses
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

        ViewBag.Total =
            businesses.Count;

        ViewBag.Pending =
            businesses.Count(x =>
                !x.IsTransferredToProspect);

        ViewBag.Transferred =
            businesses.Count(x =>
                x.IsTransferredToProspect);

        ViewBag.WithPhone =
            businesses.Count(x =>
                !string.IsNullOrWhiteSpace(x.Phone));

        return View(businesses);
    }


    // --------------------------------------------------
    // MANUEL VERİ EKLE
    // --------------------------------------------------

    [HttpGet]
    public IActionResult Create()
    {
        return View(
            new Business
            {
                Status = "Yeni",
                Source = "Manuel"
            });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Business business)
    {
        if (!ModelState.IsValid)
            return View(business);

        business.Name =
            business.Name.Trim();

        business.Phone =
            NormalizePhone(business.Phone);

        business.WhatsApp =
            NormalizePhone(
                business.WhatsApp ?? business.Phone);

        business.Email =
            string.IsNullOrWhiteSpace(business.Email)
                ? null
                : business.Email.Trim().ToLowerInvariant();

        // TELEFON DUPLICATE
        if (!string.IsNullOrWhiteSpace(business.Phone))
        {
            var duplicatePhone =
                await _context.Businesses
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.Phone == business.Phone);

            if (duplicatePhone)
            {
                ModelState.AddModelError(
                    nameof(Business.Phone),
                    "Bu telefon numarası veri havuzunda zaten mevcut.");

                return View(business);
            }
        }

        // AYNI İŞLETME + ŞEHİR DUPLICATE
        var nameKey =
            business.Name.ToLower();

        var cityKey =
            (business.City ?? "").ToLower();

        var duplicateName =
            await _context.Businesses
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Name.ToLower() == nameKey &&
                    (x.City ?? "").ToLower() == cityKey);

        if (duplicateName)
        {
            ModelState.AddModelError(
                nameof(Business.Name),
                "Bu işletme aynı şehirde veri havuzunda zaten mevcut.");

            return View(business);
        }

        business.CreatedAt =
            DateTime.Now;

        business.UpdatedAt =
            null;

        business.IsTransferredToProspect =
            false;

        _context.Businesses.Add(business);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }


    // --------------------------------------------------
    // POTANSİYEL MÜŞTERİYE AKTAR
    // --------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TransferToProspect(
        int id)
    {
        var business =
            await _context.Businesses
                .FirstOrDefaultAsync(x =>
                    x.Id == id);

        if (business == null)
            return NotFound();

        // Daha önce aktarıldıysa tekrar oluşturma.
        if (business.IsTransferredToProspect &&
            business.ProspectId.HasValue)
        {
            var oldProspectExists =
                await _context.Prospects
                    .AnyAsync(x =>
                        x.Id == business.ProspectId.Value);

            if (oldProspectExists)
            {
                return RedirectToAction(
                    "Details",
                    "Prospects",
                    new { id = business.ProspectId.Value });
            }
        }

        Prospect? prospect =
            null;

        // Öncelik telefon eşleşmesi.
        if (!string.IsNullOrWhiteSpace(business.Phone))
        {
            prospect =
                await _context.Prospects
                    .FirstOrDefaultAsync(x =>
                        x.Phone == business.Phone ||
                        x.WhatsApp == business.Phone);
        }

        // Telefon yoksa işletme + şehir üzerinden bak.
        if (prospect == null)
        {
            var name =
                business.Name.ToLower();

            var city =
                (business.City ?? "").ToLower();

            prospect =
                await _context.Prospects
                    .FirstOrDefaultAsync(x =>
                        x.BusinessName.ToLower() == name &&
                        (x.City ?? "").ToLower() == city);
        }

        // Yoksa yeni potansiyel oluştur.
        if (prospect == null)
        {
            prospect =
                new Prospect
                {
                    BusinessName =
                        business.Name,

                    Category =
                        business.Category,

                    City =
                        business.City,

                    District =
                        business.District,

                    Phone =
                        business.Phone,

                    WhatsApp =
                        business.WhatsApp,

                    Email =
                        business.Email,

                    Website =
                        business.Website,

                    Source =
                        business.Source,

                    Status =
                        "Yeni",

                    ResponsiblePerson =
                        business.Responsible,

                    Address =
                        business.Address,

                    Notes =
                        business.Notes,

                    CreatedAt =
                        DateTime.Now
                };

            _context.Prospects.Add(prospect);

            await _context.SaveChangesAsync();
        }

        business.IsTransferredToProspect =
            true;

        business.ProspectId =
            prospect.Id;

        business.Status =
            "Potansiyele Aktarıldı";

        business.UpdatedAt =
            DateTime.Now;

        await _context.SaveChangesAsync();

        return RedirectToAction(
            "Details",
            "Prospects",
            new { id = prospect.Id });
    }



    // --------------------------------------------------
    // OPENSTREETMAP'TEN ÇİĞKÖFTECİ TOPLA
    // --------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CollectOpenStreetMap(
        string city,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(city))
        {
            TempData["DataCollectionMessage"] =
                "Şehir adı girilmelidir.";

            return RedirectToAction(nameof(Index));
        }

        List<OpenStreetMapBusiness> found;

        try
        {
            found =
                await _osmService.SearchCigKofteAsync(
                    city,
                    cancellationToken);
        }
        catch (Exception ex)
        {
            TempData["DataCollectionMessage"] =
                "OpenStreetMap sorgusu başarısız: " +
                ex.Message;

            return RedirectToAction(nameof(Index));
        }

        var existing =
            await _context.Businesses
                .ToListAsync(cancellationToken);

        var byExternalId =
            existing
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.ExternalId))
                .GroupBy(x =>
                    x.ExternalId!)
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var byPhone =
            existing
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Phone))
                .GroupBy(x =>
                    x.Phone!)
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var byNameCity =
            existing
                .GroupBy(x =>
                    BuildBusinessKey(
                        x.Name,
                        x.City))
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Key))
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var added = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var item in found)
        {
            if (byExternalId.TryGetValue(
                item.ExternalId,
                out var existingById))
            {
                existingById.Name =
                    item.Name;

                existingById.Category =
                    item.Category;

                existingById.City =
                    item.City;

                existingById.District =
                    item.District;

                if (!string.IsNullOrWhiteSpace(item.Phone))
                    existingById.Phone = item.Phone;

                if (!string.IsNullOrWhiteSpace(item.WhatsApp))
                    existingById.WhatsApp = item.WhatsApp;

                if (!string.IsNullOrWhiteSpace(item.Email))
                    existingById.Email = item.Email;

                if (!string.IsNullOrWhiteSpace(item.Website))
                    existingById.Website = item.Website;

                if (!string.IsNullOrWhiteSpace(item.Address))
                    existingById.Address = item.Address;

                existingById.UpdatedAt =
                    DateTime.Now;

                updated++;
                continue;
            }

            if (!string.IsNullOrWhiteSpace(item.Phone) &&
                byPhone.ContainsKey(item.Phone))
            {
                skipped++;
                continue;
            }

            var key =
                BuildBusinessKey(
                    item.Name,
                    item.City);

            if (!string.IsNullOrWhiteSpace(key) &&
                byNameCity.ContainsKey(key))
            {
                skipped++;
                continue;
            }

            var business =
                new Business
                {
                    Name =
                        item.Name,

                    Category =
                        item.Category,

                    City =
                        item.City,

                    District =
                        item.District,

                    Phone =
                        item.Phone,

                    WhatsApp =
                        item.WhatsApp,

                    Email =
                        item.Email,

                    Website =
                        item.Website,

                    Address =
                        item.Address,

                    Source =
                        item.Source,

                    ExternalId =
                        item.ExternalId,

                    Status =
                        "Yeni",

                    IsTransferredToProspect =
                        false,

                    CreatedAt =
                        DateTime.Now
                };

            _context.Businesses.Add(business);

            byExternalId[item.ExternalId] =
                business;

            if (!string.IsNullOrWhiteSpace(item.Phone))
            {
                byPhone[item.Phone] =
                    business;
            }

            if (!string.IsNullOrWhiteSpace(key))
            {
                byNameCity[key] =
                    business;
            }

            added++;
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        TempData["DataCollectionMessage"] =
            $"OpenStreetMap: {found.Count} işletme bulundu. " +
            $"{added} yeni eklendi, " +
            $"{updated} güncellendi, " +
            $"{skipped} mükerrer atlandı.";

        return RedirectToAction(nameof(Index));
    }



    // --------------------------------------------------
    // TELEFONU OLANLARI TOPLUCA POTANSİYELE AKTAR
    // --------------------------------------------------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TransferPhoneBusinessesToProspects(
        CancellationToken cancellationToken)
    {
        var businesses =
            await _context.Businesses
                .Where(x =>
                    !x.IsTransferredToProspect &&
                    !string.IsNullOrWhiteSpace(x.Phone) &&
                    x.Status != "Mevcut Müşteri")
                .OrderBy(x => x.Name)
                .ToListAsync(cancellationToken);

        var prospects =
            await _context.Prospects
                .ToListAsync(cancellationToken);

        var customers =
            await _context.Customers
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        // Potansiyellerde telefon duplicate engeli
        var prospectsByPhone =
            prospects
                .Where(x =>
                    !string.IsNullOrWhiteSpace(
                        NormalizePhone(x.Phone)))
                .GroupBy(x =>
                    NormalizePhone(x.Phone)!)
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var prospectsByEmail =
            prospects
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Email))
                .GroupBy(x =>
                    x.Email!.Trim().ToLowerInvariant())
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var prospectsByNameCity =
            prospects
                .GroupBy(x =>
                    BuildBusinessKey(
                        x.BusinessName,
                        x.City))
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Key))
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        // Müşteride telefonla otomatik eşleşme sadece
        // o telefon CRM'de TEK müşteride bulunuyorsa yapılır.
        var uniqueCustomerPhones =
            customers
                .Select(x => new
                {
                    Customer = x,
                    Phone = NormalizePhone(x.Phone)
                })
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Phone))
                .GroupBy(x => x.Phone!)
                .Where(x => x.Count() == 1)
                .ToDictionary(
                    x => x.Key,
                    x => x.First().Customer);

        var customersByEmail =
            customers
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Email))
                .GroupBy(x =>
                    x.Email!.Trim().ToLowerInvariant())
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var mappings =
            new List<(Business Business, Prospect Prospect)>();

        var created = 0;
        var linkedExisting = 0;
        var existingCustomer = 0;

        foreach (var business in businesses)
        {
            var phone =
                NormalizePhone(business.Phone);

            var email =
                string.IsNullOrWhiteSpace(business.Email)
                    ? null
                    : business.Email
                        .Trim()
                        .ToLowerInvariant();

            // ------------------------------------------
            // ZATEN MÜŞTERİ Mİ?
            // ------------------------------------------

            var isExistingCustomer =
                email != null &&
                customersByEmail.ContainsKey(email);

            if (!isExistingCustomer &&
                !string.IsNullOrWhiteSpace(phone))
            {
                isExistingCustomer =
                    uniqueCustomerPhones.ContainsKey(phone);
            }

            if (isExistingCustomer)
            {
                business.Status =
                    "Mevcut Müşteri";

                business.UpdatedAt =
                    DateTime.Now;

                existingCustomer++;
                continue;
            }

            // ------------------------------------------
            // ZATEN POTANSİYEL Mİ?
            // ------------------------------------------

            Prospect? prospect =
                null;

            if (!string.IsNullOrWhiteSpace(phone))
            {
                prospectsByPhone.TryGetValue(
                    phone,
                    out prospect);
            }

            if (prospect == null &&
                email != null)
            {
                prospectsByEmail.TryGetValue(
                    email,
                    out prospect);
            }

            var nameCityKey =
                BuildBusinessKey(
                    business.Name,
                    business.City);

            if (prospect == null &&
                !string.IsNullOrWhiteSpace(nameCityKey))
            {
                prospectsByNameCity.TryGetValue(
                    nameCityKey,
                    out prospect);
            }

            // ------------------------------------------
            // YENİ POTANSİYEL
            // ------------------------------------------

            if (prospect == null)
            {
                var whatsapp =
                    IsMobilePhone(business.WhatsApp)
                        ? NormalizePhone(business.WhatsApp)
                        : IsMobilePhone(phone)
                            ? phone
                            : null;

                prospect =
                    new Prospect
                    {
                        BusinessName =
                            business.Name,

                        Category =
                            business.Category,

                        City =
                            business.City,

                        District =
                            business.District,

                        Phone =
                            phone,

                        WhatsApp =
                            whatsapp,

                        Email =
                            business.Email,

                        Website =
                            business.Website,

                        Source =
                            business.Source,

                        Status =
                            "Yeni",

                        ResponsiblePerson =
                            business.Responsible,

                        Address =
                            business.Address,

                        Notes =
                            business.Notes,

                        CreatedAt =
                            DateTime.Now
                    };

                _context.Prospects.Add(prospect);

                if (!string.IsNullOrWhiteSpace(phone))
                {
                    prospectsByPhone[phone] =
                        prospect;
                }

                if (email != null)
                {
                    prospectsByEmail[email] =
                        prospect;
                }

                if (!string.IsNullOrWhiteSpace(nameCityKey))
                {
                    prospectsByNameCity[nameCityKey] =
                        prospect;
                }

                created++;
            }
            else
            {
                linkedExisting++;
            }

            mappings.Add(
                (business, prospect));
        }

        // Yeni Prospect ID'leri oluşsun.
        await _context.SaveChangesAsync(
            cancellationToken);

        foreach (var mapping in mappings)
        {
            mapping.Business.IsTransferredToProspect =
                true;

            mapping.Business.ProspectId =
                mapping.Prospect.Id;

            mapping.Business.Status =
                "Potansiyele Aktarıldı";

            mapping.Business.UpdatedAt =
                DateTime.Now;
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        TempData["DataCollectionMessage"] =
            $"Toplu aktarım tamamlandı. " +
            $"{created} yeni potansiyel oluşturuldu, " +
            $"{linkedExisting} mevcut potansiyelle eşleşti, " +
            $"{existingCustomer} zaten müşteri olduğu için aktarılmadı.";

        return RedirectToAction(nameof(Index));
    }


    private static bool IsMobilePhone(
        string? value)
    {
        var phone =
            NormalizePhone(value);

        return
            !string.IsNullOrWhiteSpace(phone) &&
            phone.StartsWith("+905") &&
            phone.Length == 13;
    }
    private static string BuildBusinessKey(
        string? name,
        string? city)
    {
        static string Clean(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "";

            return new string(
                value
                    .ToLowerInvariant()
                    .Where(char.IsLetterOrDigit)
                    .ToArray());
        }

        return $"{Clean(name)}|{Clean(city)}";
    }
    private static string? NormalizePhone(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var digits =
            Regex.Replace(
                value,
                @"\D",
                "");

        if (digits.StartsWith("0090"))
            digits = digits[2..];

        if (digits.Length == 11 &&
            digits.StartsWith("0"))
        {
            digits =
                "90" + digits[1..];
        }
        else if (
            digits.Length == 10 &&
            digits.StartsWith("5"))
        {
            digits =
                "90" + digits;
        }

        if (digits.Length == 12 &&
            digits.StartsWith("90"))
        {
            return "+" + digits;
        }

        return value.Trim();
    }
}




