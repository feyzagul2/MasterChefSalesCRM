using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        public Order? Order { get; set; }

        // Eski IdeaSoft ürünü artık WordPress'te yoksa null olabilir.
        public int? ProductId { get; set; }

        public Product? Product { get; set; }

        // Sipariş anındaki ürün adını daima sakla.
        [Required]
        [MaxLength(300)]
        public string ProductName { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? ProductCode { get; set; }

        [MaxLength(150)]
        public string? Barcode { get; set; }

        [MaxLength(100)]
        public string? PackageSize { get; set; }

        public decimal Quantity { get; set; }

        // Sipariş / teklif anındaki liste birim fiyatı
        public decimal UnitPrice { get; set; }

        // Teklif -> sipariş akışından gelen indirim alanları
        public decimal DiscountRate { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal VatRate { get; set; }

        // İskonto sonrası, KDV hariç tutar
        public decimal SubTotal { get; set; }

        public decimal VatAmount { get; set; }

        public decimal TotalAmount { get; set; }

        [MaxLength(50)]
        public string Source { get; set; } = "CRM";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
