using ClosedXML.Excel;
using MasterChefSalesCRM.Data;
using MasterChefSalesCRM.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MasterChefSalesCRM.Services;

public sealed class IdeaSoftCustomerImportService
{
    private readonly ApplicationDbContext _context;

    public IdeaSoftCustomerImportService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IdeaSoftCustomerImportResult> ImportAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "IdeaSoft Excel dosyası bulunamadı.",
                filePath);
        }

        using var workbook =
            new XLWorkbook(filePath);

        var sheet =
            workbook.Worksheets.First();

        var headerMap =
            sheet.Row(1)
                .CellsUsed()
                .ToDictionary(
                    x => x.GetString().Trim(),
                    x => x.Address.ColumnNumber,
                    StringComparer.OrdinalIgnoreCase);

        string Cell(
            IXLRow row,
            string header)
        {
            if (!headerMap.TryGetValue(
                header,
                out var column))
            {
                return "";
            }

            return row
                .Cell(column)
                .GetFormattedString()
                .Trim();
        }

        var customers =
            await _context.Customers
                .ToListAsync(cancellationToken);

        var byIdeaSoftId =
            customers
                .Where(x => x.IdeaSoftMemberId.HasValue)
                .GroupBy(x => x.IdeaSoftMemberId!.Value)
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var byEmail =
            customers
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x.Email))
                .GroupBy(
                    x => x.Email!.Trim().ToLowerInvariant())
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var byPhone =
            customers
                .Select(x => new
                {
                    Customer = x,
                    Phone = NormalizeTurkishMobile(x.Phone)
                })
                .Where(x =>
                    IsUsableMobileForMatching(x.Phone))
                .GroupBy(x => x.Phone!)
                .Where(x => x.Count() == 1)
                .ToDictionary(
                    x => x.Key,
                    x => x.First().Customer);

        var added = 0;
        var updated = 0;
        var skipped = 0;
        var total = 0;

        var lastRow =
            sheet.LastRowUsed()?.RowNumber() ?? 1;

        for (var rowNumber = 2;
             rowNumber <= lastRow;
             rowNumber++)
        {
            var row =
                sheet.Row(rowNumber);

            var idText =
                Cell(row, "ID");

            if (!int.TryParse(
                idText,
                out var ideaSoftId))
            {
                skipped++;
                continue;
            }

            total++;

            var firstName =
                Cell(row, "Adı");

            var lastName =
                Cell(row, "Soyadı");

            var fullName =
                $"{firstName} {lastName}".Trim();

            var email =
                Cell(row, "Email")
                    .Trim()
                    .ToLowerInvariant();

            var mobile =
                Cell(row, "Cep Telefonu");

            var landline =
                Cell(row, "Telefon");

            var rawPhone =
                !string.IsNullOrWhiteSpace(mobile)
                    ? mobile
                    : landline;

            var normalizedPhone =
                NormalizeTurkishMobile(rawPhone);

            var city =
                Cell(row, "Şehir");

            if (string.IsNullOrWhiteSpace(city))
            {
                city =
                    Cell(row, "Diğer Şehir");
            }

            var district =
                Cell(row, "İlçe");

            var address =
                Cell(row, "Adres");

            var memberGroup =
                Cell(row, "Üye Grubu");

            var registeredAt =
                ParseIdeaSoftDate(
                    Cell(row, "Kayıt Tarihi"));

            var lastLoginAt =
                ParseIdeaSoftDate(
                    Cell(row, "Son Giriş Tarihi"));

            var points =
                ParseDecimal(
                    Cell(row, "Puan"));

            Customer? customer = null;

            // 1) En güçlü eşleşme: IdeaSoft ID
            if (byIdeaSoftId.TryGetValue(
                ideaSoftId,
                out var byIdCustomer))
            {
                customer =
                    byIdCustomer;
            }

            // 2) E-posta
            if (customer == null &&
                !string.IsNullOrWhiteSpace(email) &&
                byEmail.TryGetValue(
                    email,
                    out var byEmailCustomer))
            {
                customer =
                    byEmailCustomer;
            }

            // 3) Geçerli ve tekil cep telefonu
            if (customer == null &&
                IsUsableMobileForMatching(
                    normalizedPhone) &&
                byPhone.TryGetValue(
                    normalizedPhone!,
                    out var byPhoneCustomer))
            {
                customer =
                    byPhoneCustomer;
            }

            if (customer == null)
            {
                customer =
                    new Customer
                    {
                        BusinessName =
                            !string.IsNullOrWhiteSpace(
                                fullName)
                                ? fullName
                                : !string.IsNullOrWhiteSpace(
                                    email)
                                    ? email
                                    : $"IdeaSoft #{ideaSoftId}",

                        Category =
                            "IdeaSoft Müşterisi",

                        ProspectCreatedAt =
                            registeredAt
                            ?? DateTime.Now,

                        ConvertedAt =
                            registeredAt
                            ?? DateTime.Now,

                        Status =
                            "Aktif",

                        Source =
                            "IdeaSoft",

                        Notes =
                            "IdeaSoft üye listesinden aktarıldı."
                    };

                _context.Customers.Add(
                    customer);

                added++;
            }
            else
            {
                updated++;
            }

            customer.IdeaSoftMemberId =
                ideaSoftId;

            customer.Email =
                NullIfEmpty(email);

            customer.IdeaSoftMemberGroup =
                NullIfEmpty(memberGroup);

            customer.BusinessName =
                !string.IsNullOrWhiteSpace(
                    fullName)
                    ? fullName
                    : customer.BusinessName;

            customer.City =
                NullIfEmpty(city);

            customer.District =
                NullIfEmpty(district);

            customer.Address =
                NullIfEmpty(address);

            customer.Phone =
                NullIfEmpty(
                    normalizedPhone ?? rawPhone);

            // İletişim numarası olarak tutuluyor.
            // Bu alan pazarlama izni anlamına gelmez.
            customer.WhatsApp =
                NullIfEmpty(
                    normalizedPhone ?? rawPhone);

            customer.IdeaSoftRegisteredAt =
                registeredAt;

            customer.IdeaSoftLastLoginAt =
                lastLoginAt;

            customer.IdeaSoftPoints =
                points;

            customer.PhonePermission =
                IsOpen(
                    Cell(row, "Telefon İzni"));

            customer.SmsPermission =
                IsOpen(
                    Cell(row, "Sms İzni"));

            customer.EmailPermission =
                IsOpen(
                    Cell(row, "Mail Listesi"));

            customer.KvkkApproved =
                string.Equals(
                    Cell(row, "KVKK Onayı"),
                    "Evet",
                    StringComparison.OrdinalIgnoreCase);

            // Excel'de WhatsApp'a özel onay yok.
            // Güvenli tarafta kalıyoruz.
            customer.WhatsAppMarketingConsent =
                false;

            customer.Source =
                "IdeaSoft";

            customer.UpdatedAt =
                DateTime.Now;

            byIdeaSoftId[
                ideaSoftId] = customer;

            if (!string.IsNullOrWhiteSpace(email))
            {
                byEmail[email] =
                    customer;
            }

            if (IsUsableMobileForMatching(
                normalizedPhone))
            {
                byPhone[normalizedPhone!] =
                    customer;
            }
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        return new IdeaSoftCustomerImportResult
        {
            Success = true,
            TotalRows = total,
            Added = added,
            Updated = updated,
            Skipped = skipped
        };
    }

    private static string? NullIfEmpty(
        string? value)
    {
        value =
            value?.Trim();

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static bool IsOpen(
        string? value)
    {
        return string.Equals(
            value?.Trim(),
            "Açık",
            StringComparison.OrdinalIgnoreCase);
    }

    private static DateTime? ParseIdeaSoftDate(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var culture =
            CultureInfo.GetCultureInfo(
                "tr-TR");

        string[] formats =
        {
            "dd/MM/yyyy HH:mm:ss",
            "dd/MM/yyyy HH:mm",
            "dd.MM.yyyy HH:mm:ss",
            "dd.MM.yyyy HH:mm",
            "dd/MM/yyyy"
        };

        if (DateTime.TryParseExact(
            value.Trim(),
            formats,
            culture,
            DateTimeStyles.None,
            out var exact))
        {
            return exact;
        }

        if (DateTime.TryParse(
            value,
            culture,
            DateTimeStyles.None,
            out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static decimal ParseDecimal(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0m;
        }

        var culture =
            CultureInfo.GetCultureInfo(
                "tr-TR");

        return decimal.TryParse(
            value,
            NumberStyles.Any,
            culture,
            out var result)
                ? result
                : 0m;
    }

    private static string? NormalizeTurkishMobile(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits =
            Regex.Replace(
                value,
                @"\D",
                "");

        if (digits.StartsWith("0090"))
        {
            digits =
                digits[2..];
        }

        if (digits.Length == 11 &&
            digits.StartsWith("0"))
        {
            digits =
                "90" + digits[1..];
        }
        else if (digits.Length == 10 &&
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

        // Geçersiz/test numaralarda veriyi çöpe atmıyoruz.
        // Orijinal değer saklanabilir, fakat eşleştirmede kullanılmaz.
        return value.Trim();
    }

    private static bool IsUsableMobileForMatching(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var digits =
            Regex.Replace(
                value,
                @"\D",
                "");

        if (digits.Length != 12 ||
            !digits.StartsWith("905"))
        {
            return false;
        }

        var local =
            digits[2..];

        // 1111111111 vb. test numaralarını eşleştirmede kullanma.
        if (local.Distinct().Count() <= 2)
        {
            return false;
        }

        return true;
    }
}

public sealed class IdeaSoftCustomerImportResult
{
    public bool Success { get; set; }

    public int TotalRows { get; set; }

    public int Added { get; set; }

    public int Updated { get; set; }

    public int Skipped { get; set; }
}
