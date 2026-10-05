using System.Text.Json;

namespace MasterChefSalesCRM.Services;

public sealed class OpenStreetMapBusinessService
{
    private readonly HttpClient _httpClient;

    private static readonly string[] Endpoints =
    {
        "https://overpass.kumi.systems/api/interpreter",
        "https://overpass-api.de/api/interpreter"
    };

    public OpenStreetMapBusinessService(
        HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<OpenStreetMapBusiness>>
        SearchCigKofteAsync(
            string city,
            CancellationToken cancellationToken = default)
    {
        city = city.Trim();

        if (string.IsNullOrWhiteSpace(city))
            return new();

        var safeCity =
            city
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"");

        // Türkiye'de il düzeyini hedefliyoruz.
        // Önce sadece restoran / fast_food / cafe gibi
        // ilgili POI'lerde isim arıyoruz.
        var query = $"""
[out:json][timeout:35];

area
  ["boundary"="administrative"]
  ["admin_level"="4"]
  ["name"="{safeCity}"]
  ->.searchArea;

(
  nwr
    ["amenity"~"restaurant|fast_food|cafe"]
    ["name"~"çiğ.?köfte|cig.?kofte|çiğköfte|cigkofte",i]
    (area.searchArea);

  nwr
    ["amenity"~"restaurant|fast_food|cafe"]
    ["brand"~"çiğ.?köfte|cig.?kofte|çiğköfte|cigkofte",i]
    (area.searchArea);

  nwr
    ["cuisine"~"cig_kofte|çiğ_köfte|çiğköfte|çiğ köfte",i]
    (area.searchArea);
);

out center tags;
""";

        Exception? lastException = null;

        foreach (var endpoint in Endpoints)
        {
            try
            {
                using var content =
                    new FormUrlEncodedContent(
                        new[]
                        {
                            new KeyValuePair<string, string>(
                                "data",
                                query)
                        });

                using var response =
                    await _httpClient.PostAsync(
                        endpoint,
                        content,
                        cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    lastException =
                        new InvalidOperationException(
                            $"{endpoint} HTTP {(int)response.StatusCode}");

                    continue;
                }

                var json =
                    await response.Content
                        .ReadAsStringAsync(
                            cancellationToken);

                return ParseBusinesses(
                    json,
                    city);
            }
            catch (OperationCanceledException)
                when (!cancellationToken.IsCancellationRequested)
            {
                lastException =
                    new TimeoutException(
                        $"{endpoint} zaman aşımına uğradı.");
            }
            catch (Exception ex)
            {
                lastException = ex;
            }
        }

        throw new InvalidOperationException(
            "OpenStreetMap sunucularından veri alınamadı. " +
            (lastException?.Message ?? "Bilinmeyen hata."));
    }


    private static List<OpenStreetMapBusiness>
        ParseBusinesses(
            string json,
            string requestedCity)
    {
        using var document =
            JsonDocument.Parse(json);

        var result =
            new List<OpenStreetMapBusiness>();

        if (!document.RootElement.TryGetProperty(
            "elements",
            out var elements))
        {
            return result;
        }

        foreach (var element in elements.EnumerateArray())
        {
            if (!element.TryGetProperty(
                "tags",
                out var tags))
            {
                continue;
            }

            var name =
                GetTag(tags, "name")
                ?? GetTag(tags, "brand");

            if (string.IsNullOrWhiteSpace(name))
                continue;

            var type =
                element.TryGetProperty(
                    "type",
                    out var typeProp)
                        ? typeProp.GetString()
                        : null;

            var id =
                element.TryGetProperty(
                    "id",
                    out var idProp)
                        ? idProp.GetInt64()
                        : 0;

            if (string.IsNullOrWhiteSpace(type) ||
                id == 0)
            {
                continue;
            }

            var phone =
                GetTag(tags, "contact:phone")
                ?? GetTag(tags, "phone");

            var email =
                GetTag(tags, "contact:email")
                ?? GetTag(tags, "email");

            var website =
                GetTag(tags, "contact:website")
                ?? GetTag(tags, "website");

            var district =
                GetTag(tags, "addr:district")
                ?? GetTag(tags, "addr:suburb")
                ?? GetTag(tags, "addr:neighbourhood");

            result.Add(
                new OpenStreetMapBusiness
                {
                    ExternalId =
                        $"osm:{type}:{id}",

                    Name =
                        name.Trim(),

                    Category =
                        "Çiğköfteci",

                    City =
                        GetTag(tags, "addr:city")
                        ?? requestedCity,

                    District =
                        district,

                    Phone =
                        NormalizePhone(phone),

                    WhatsApp =
                        NormalizePhone(phone),

                    Email =
                        email?.Trim(),

                    Website =
                        website?.Trim(),

                    Address =
                        BuildAddress(tags),

                    Source =
                        "OpenStreetMap"
                });
        }

        return result
            .GroupBy(x => x.ExternalId)
            .Select(x => x.First())
            .OrderBy(x => x.Name)
            .ToList();
    }


    private static string? GetTag(
        JsonElement tags,
        string key)
    {
        if (!tags.TryGetProperty(
            key,
            out var value))
        {
            return null;
        }

        var text =
            value.GetString()?.Trim();

        return string.IsNullOrWhiteSpace(text)
            ? null
            : text;
    }


    private static string? BuildAddress(
        JsonElement tags)
    {
        var parts =
            new[]
            {
                GetTag(tags, "addr:street"),
                GetTag(tags, "addr:housenumber"),
                GetTag(tags, "addr:neighbourhood"),
                GetTag(tags, "addr:suburb")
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

        var firstNumber =
            value
                .Split(
                    new[] { ';', ',' },
                    StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault()
                ?.Trim();

        if (string.IsNullOrWhiteSpace(firstNumber))
            return null;

        var digits =
            new string(
                firstNumber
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

        return firstNumber;
    }
}


public sealed class OpenStreetMapBusiness
{
    public string ExternalId { get; set; } = "";

    public string Name { get; set; } = "";

    public string Category { get; set; } = "";

    public string City { get; set; } = "";

    public string? District { get; set; }

    public string? Phone { get; set; }

    public string? WhatsApp { get; set; }

    public string? Email { get; set; }

    public string? Website { get; set; }

    public string? Address { get; set; }

    public string Source { get; set; } = "OpenStreetMap";
}
