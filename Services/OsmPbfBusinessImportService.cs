using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.EntityFrameworkCore;
using OsmSharp;
using OsmSharp.Streams;

namespace MasterChefSalesCRM.Services;

public sealed class OsmPbfBusinessImportService
{
    private readonly ApplicationDbContext _context;

    public OsmPbfBusinessImportService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<OsmPbfImportResult> ImportCigKofteAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "Türkiye OSM PBF dosyası bulunamadı.",
                filePath);
        }

        var existing =
            await _context.Businesses
                .ToListAsync(cancellationToken);

        var byExternalId =
            existing
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.ExternalId))
                .GroupBy(x => x.ExternalId!)
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var byPhone =
            existing
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Phone))
                .GroupBy(x => x.Phone!)
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var added = 0;
        var updated = 0;
        var skipped = 0;
        var matched = 0;

        var incomingExternalIds =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        using var stream =
            File.OpenRead(filePath);

        var source =
            new PBFOsmStreamSource(stream);

        foreach (var geo in source)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (geo.Tags == null)
                continue;

            var name =
                GetTag(geo, "name")
                ?? GetTag(geo, "brand");

            var cuisine =
                GetTag(geo, "cuisine");

            var brand =
                GetTag(geo, "brand");

            if (!LooksLikeCigKofte(geo))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(name))
                continue;

            matched++;

            var externalId =
                BuildExternalId(geo);

            incomingExternalIds.Add(
                externalId);

            var phone =
                NormalizePhone(
                    GetTag(geo, "contact:phone")
                    ?? GetTag(geo, "phone"));

            var email =
                GetTag(geo, "contact:email")
                ?? GetTag(geo, "email");

            var website =
                GetTag(geo, "contact:website")
                ?? GetTag(geo, "website");

            var city =
                GetTag(geo, "addr:province")
                ?? GetTag(geo, "addr:city");

            var district =
                GetTag(geo, "addr:district")
                ?? GetTag(geo, "addr:suburb")
                ?? GetTag(geo, "addr:neighbourhood");

            var address =
                BuildAddress(geo);

            if (byExternalId.TryGetValue(
                externalId,
                out var existingBusiness))
            {
                existingBusiness.Name =
                    name;

                existingBusiness.Category =
                    "Çiğköfteci";

                if (!string.IsNullOrWhiteSpace(city))
                    existingBusiness.City = city;

                if (!string.IsNullOrWhiteSpace(district))
                    existingBusiness.District = district;

                if (!string.IsNullOrWhiteSpace(phone))
                    existingBusiness.Phone = phone;

                if (!string.IsNullOrWhiteSpace(email))
                    existingBusiness.Email = email;

                if (!string.IsNullOrWhiteSpace(website))
                    existingBusiness.Website = website;

                if (!string.IsNullOrWhiteSpace(address))
                    existingBusiness.Address = address;

                existingBusiness.Source =
                    "OpenStreetMap";

                existingBusiness.UpdatedAt =
                    DateTime.Now;

                updated++;
                continue;
            }

            if (!string.IsNullOrWhiteSpace(phone) &&
                byPhone.ContainsKey(phone))
            {
                skipped++;
                continue;
            }

            var business =
                new Business
                {
                    Name =
                        name,

                    Category =
                        "Çiğköfteci",

                    City =
                        city,

                    District =
                        district,

                    Phone =
                        phone,

                    WhatsApp =
                        phone,

                    Email =
                        email,

                    Website =
                        website,

                    Address =
                        address,

                    Source =
                        "OpenStreetMap",

                    ExternalId =
                        externalId,

                    Status =
                        "Yeni",

                    IsTransferredToProspect =
                        false,

                    CreatedAt =
                        DateTime.Now
                };

            _context.Businesses.Add(business);

            byExternalId[externalId] =
                business;

            if (!string.IsNullOrWhiteSpace(phone))
            {
                byPhone[phone] =
                    business;
            }

            added++;

            // Büyük importta belleği ve change tracker'ı rahatlat.
            if (added % 250 == 0)
            {
                await _context.SaveChangesAsync(
                    cancellationToken);
            }
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        // Yeni OSM taramasında artık eşleşmeyen eski ham
        // kayıtları temizle. Potansiyele aktarılmış olanlara dokunma.
        var staleBusinesses =
            await _context.Businesses
                .Where(x =>
                    x.Source == "OpenStreetMap" &&
                    !x.IsTransferredToProspect &&
                    x.ExternalId != null)
                .ToListAsync(cancellationToken);

        staleBusinesses =
            staleBusinesses
                .Where(x =>
                    !incomingExternalIds.Contains(
                        x.ExternalId!))
                .ToList();

        var deletedStale =
            staleBusinesses.Count;

        if (deletedStale > 0)
        {
            _context.Businesses.RemoveRange(
                staleBusinesses);

            await _context.SaveChangesAsync(
                cancellationToken);
        }

        return new OsmPbfImportResult
        {
            Success = true,
            MatchedObjects = matched,
            Added = added,
            Updated = updated,
            Skipped = skipped,
            DeletedStale = deletedStale
        };
    }


    private static bool LooksLikeCigKofte(
        OsmGeo geo)
    {
        var name =
            GetTag(geo, "name");

        var brand =
            GetTag(geo, "brand");

        var cuisine =
            GetTag(geo, "cuisine");

        var amenity =
            GetTag(geo, "amenity");

        var shop =
            GetTag(geo, "shop");

        var isCommercialPlace =
            amenity is "fast_food"
                or "restaurant"
                or "cafe"
            ||
            shop is "food"
                or "deli"
                or "convenience";

        if (!isCommercialPlace)
            return false;

        static string Clean(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "";

            return value
                .ToLowerInvariant()
                .Replace("ı", "i")
                .Replace("ğ", "g")
                .Replace("ö", "o")
                .Replace("ü", "u")
                .Replace("ş", "s")
                .Replace("ç", "c")
                .Replace("_", " ")
                .Trim();
        }

        var text =
            $"{Clean(name)} {Clean(brand)} {Clean(cuisine)}";

        return
            text.Contains("cig kofte") ||
            text.Contains("cigkofte") ||
            text.Contains("komagene") ||
            text.Contains("oses") ||
            text.Contains("battalbey");
    }

    private static string BuildExternalId(
        OsmGeo geo)
    {
        var type =
            geo.Type switch
            {
                OsmGeoType.Node => "node",
                OsmGeoType.Way => "way",
                OsmGeoType.Relation => "relation",
                _ => "unknown"
            };

        return $"osm:{type}:{geo.Id}";
    }


    private static string? GetTag(
        OsmGeo geo,
        string key)
    {
        if (geo.Tags == null)
            return null;

        return geo.Tags.TryGetValue(
            key,
            out var value)
                ? value?.Trim()
                : null;
    }


    private static string? BuildAddress(
        OsmGeo geo)
    {
        var parts =
            new[]
            {
                GetTag(geo, "addr:street"),
                GetTag(geo, "addr:housenumber"),
                GetTag(geo, "addr:neighbourhood"),
                GetTag(geo, "addr:district"),
                GetTag(geo, "addr:city")
            }
            .Where(x =>
                !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToArray();

        return parts.Length == 0
            ? null
            : string.Join(" ", parts);
    }


    private static string? NormalizePhone(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var first =
            value
                .Split(
                    new[] { ';', ',' },
                    StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault()
                ?.Trim();

        if (string.IsNullOrWhiteSpace(first))
            return null;

        var digits =
            new string(
                first
                    .Where(char.IsDigit)
                    .ToArray());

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

        return first;
    }
}


public sealed class OsmPbfImportResult
{
    public bool Success { get; set; }

    public int MatchedObjects { get; set; }

    public int Added { get; set; }

    public int Updated { get; set; }

    public int Skipped { get; set; }

    public int DeletedStale { get; set; }
}





