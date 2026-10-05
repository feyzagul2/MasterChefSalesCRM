using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Product
    {
        public int Id { get; set; }

        // WooCommerce'daki benzersiz ürün ID'si
        public long? WooCommerceId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? ProductCode { get; set; }

        [MaxLength(200)]
        public string? Category { get; set; }

        [MaxLength(100)]
        public string? PackageSize { get; set; }

        public int? UnitsPerCase { get; set; }

        public decimal SalePrice { get; set; }

        public decimal VatRate { get; set; }

        [MaxLength(100)]
        public string? Barcode { get; set; }

        // Hem local upload hem de WooCommerce görsel URL'si kullanılabilir
        [MaxLength(2000)]
        public string? ImagePath { get; set; }

        public int? StockQuantity { get; set; }

        [MaxLength(50)]
        public string? StockStatus { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(4000)]
        public string? Notes { get; set; }

        [MaxLength(50)]
        public string Source { get; set; } = "CRM";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }
    }
}
