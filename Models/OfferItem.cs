using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class OfferItem
    {
        public int Id { get; set; }

        // Hangi teklife ait
        public int OfferId { get; set; }
        public Offer? Offer { get; set; }

        // Hangi ürün
        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Ürün bilgilerini teklif tarihinde saklarız
        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? PackageSize { get; set; }

        // Miktar
        public decimal Quantity { get; set; }

        // Birim fiyat
        public decimal UnitPrice { get; set; }

        // İskonto yüzdesi
        public decimal DiscountRate { get; set; }

        // İskonto tutarı
        public decimal DiscountAmount { get; set; }

        // İskonto sonrası KDV hariç tutar
        public decimal SubTotal { get; set; }

        // KDV oranı
        public decimal VatRate { get; set; }

        // KDV tutarı
        public decimal VatAmount { get; set; }

        // KDV dahil satır toplamı
        public decimal TotalAmount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}