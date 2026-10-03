using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Product
    {
        public int Id { get; set; }

        // ÜRÜN ADI
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        // ÜRÜN KODU
        [MaxLength(50)]
        public string? ProductCode { get; set; }

        // KATEGORİ
        [MaxLength(100)]
        public string? Category { get; set; }

        // GRAMAJ / AMBALAJ
        // Örn: 730 g, 9 kg, 500 ml
        [MaxLength(100)]
        public string? PackageSize { get; set; }

        // KOLİ İÇİ ADET
        public int? UnitsPerCase { get; set; }

        // SATIŞ FİYATI
        public decimal SalePrice { get; set; }

        // KDV ORANI
        // Örn: 1 veya 10
        public decimal VatRate { get; set; }

        // BARKOD
        [MaxLength(100)]
        public string? Barcode { get; set; }
        // ÜRÜN FOTOĞRAFI
        [MaxLength(500)]
        public string? ImagePath { get; set; }

        // ÜRÜN DURUMU
        public bool IsActive { get; set; } = true;

        // NOT
        [MaxLength(1000)]
        public string? Notes { get; set; }

        // OLUŞTURULMA TARİHİ
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // SON GÜNCELLEME
        public DateTime? UpdatedAt { get; set; }
    }
}