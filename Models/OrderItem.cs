using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        public Order? Order { get; set; }

        [Required]
        public int ProductId { get; set; }

        public Product? Product { get; set; }

        // Sipariş anındaki ürün adını saklarız.
        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        // Örn: 9 KG, 730 GR, 500 ML
        [MaxLength(100)]
        public string? PackageSize { get; set; }

        // Sipariş miktarı
        public decimal Quantity { get; set; }

        // Sipariş / teklif anındaki liste birim fiyatı
        public decimal UnitPrice { get; set; }

        // İskonto oranı (%)
        public decimal DiscountRate { get; set; }

        // İskonto tutarı
        public decimal DiscountAmount { get; set; }

        // Sipariş anındaki KDV oranı
        public decimal VatRate { get; set; }

        // İskonto sonrası, KDV hariç tutar
        public decimal SubTotal { get; set; }

        // KDV tutarı
        public decimal VatAmount { get; set; }

        // KDV dahil satır toplamı
        public decimal TotalAmount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}