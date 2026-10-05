using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace MasterChefSalesCRM.Services;

public sealed class WooCommerceService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public WooCommerceService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    private HttpRequestMessage CreateRequest(string url)
    {
        var consumerKey =
            _configuration["WooCommerce:ConsumerKey"]
            ?? throw new InvalidOperationException(
                "WooCommerce ConsumerKey bulunamadı.");

        var consumerSecret =
            _configuration["WooCommerce:ConsumerSecret"]
            ?? throw new InvalidOperationException(
                "WooCommerce ConsumerSecret bulunamadı.");

        var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                url);

        var authValue =
            Convert.ToBase64String(
                Encoding.UTF8.GetBytes(
                    $"{consumerKey}:{consumerSecret}"));

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Basic",
                authValue);

        return request;
    }

    public async Task<List<WooCommerceProductDto>>
        GetAllProductsAsync(
            CancellationToken cancellationToken = default)
    {
        var baseUrl =
            _configuration["WooCommerce:BaseUrl"]?
                .TrimEnd('/')
            ?? throw new InvalidOperationException(
                "WooCommerce BaseUrl bulunamadı.");

        var allProducts =
            new List<WooCommerceProductDto>();

        const int perPage = 100;

        var page = 1;

        while (true)
        {
            var url =
                $"{baseUrl}/wp-json/wc/v3/products" +
                $"?per_page={perPage}" +
                $"&page={page}" +
                $"&status=any";

            using var request =
                CreateRequest(url);

            using var response =
                await _httpClient.SendAsync(
                    request,
                    cancellationToken);

            var json =
                await response.Content
                    .ReadAsStringAsync(
                        cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"WooCommerce API hatası: " +
                    $"{(int)response.StatusCode} " +
                    $"{response.ReasonPhrase}\n{json}");
            }

            var pageProducts =
                JsonSerializer.Deserialize<
                    List<WooCommerceProductDto>>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    })
                ?? new List<WooCommerceProductDto>();

            allProducts.AddRange(pageProducts);

            if (pageProducts.Count < perPage)
            {
                break;
            }

            page++;
        }

        return allProducts;
    }

    public async Task<WooCommerceTestResult>
        TestConnectionAsync(
            CancellationToken cancellationToken = default)
    {
        try
        {
            var products =
                await GetAllProductsAsync(
                    cancellationToken);

            return new WooCommerceTestResult
            {
                Success = true,
                StatusCode = 200,
                Message =
                    "WooCommerce bağlantısı başarılı.",
                TotalProducts = products.Count,
                SampleProducts =
                    products
                        .Take(5)
                        .Select(
                            x =>
                                new WooCommerceProductSample
                                {
                                    Id = x.Id,
                                    Name = x.Name,
                                    Sku = x.Sku,
                                    Price = x.Price,
                                    Status = x.Status
                                })
                        .ToList()
            };
        }
        catch (Exception ex)
        {
            return new WooCommerceTestResult
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    public static decimal ParsePrice(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }

        return decimal.TryParse(
            value,
            NumberStyles.Any,
            CultureInfo.InvariantCulture,
            out var result)
                ? result
                : 0;
    }

    public static string? CleanHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var text =
            Regex.Replace(
                html,
                "<.*?>",
                " ");

        text =
            System.Net.WebUtility.HtmlDecode(
                text);

        text =
            Regex.Replace(
                text,
                @"\s+",
                " ")
            .Trim();

        return text;
    }
}

public sealed class WooCommerceProductDto
{
    public long Id { get; set; }

    public string? Name { get; set; }

    public string? Sku { get; set; }

    public string? Price { get; set; }

    public string? Status { get; set; }

    public string? Description { get; set; }

    [JsonPropertyName("short_description")]
    public string? ShortDescription { get; set; }

    [JsonPropertyName("stock_quantity")]
    public int? StockQuantity { get; set; }

    [JsonPropertyName("stock_status")]
    public string? StockStatus { get; set; }

    public List<WooCommerceCategoryDto>
        Categories { get; set; } = new();

    public List<WooCommerceImageDto>
        Images { get; set; } = new();
}

public sealed class WooCommerceCategoryDto
{
    public long Id { get; set; }

    public string? Name { get; set; }

    public string? Slug { get; set; }
}

public sealed class WooCommerceImageDto
{
    public long Id { get; set; }

    public string? Src { get; set; }

    public string? Name { get; set; }

    public string? Alt { get; set; }
}

public sealed class WooCommerceTestResult
{
    public bool Success { get; set; }

    public int? StatusCode { get; set; }

    public string Message { get; set; } = "";

    public int? TotalProducts { get; set; }

    public string? ApiResponse { get; set; }

    public List<WooCommerceProductSample>
        SampleProducts { get; set; } = new();
}

public sealed class WooCommerceProductSample
{
    public long Id { get; set; }

    public string? Name { get; set; }

    public string? Sku { get; set; }

    public string? Price { get; set; }

    public string? Status { get; set; }
}
