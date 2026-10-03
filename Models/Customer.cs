using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Customer
    {
        public int Id { get; set; }

        // HANGİ POTANSİYEL MÜŞTERİDEN DÖNÜŞTÜ
        public int? ProspectId { get; set; }

        [Required]
        [MaxLength(200)]
        public string BusinessName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Category { get; set; }

        [MaxLength(100)]
        public string? City { get; set; }

        [MaxLength(100)]
        public string? District { get; set; }

        [MaxLength(30)]
        public string? Phone { get; set; }

        [MaxLength(30)]
        public string? WhatsApp { get; set; }

        [MaxLength(150)]
        public string? ResponsiblePerson { get; set; }

        [MaxLength(500)]
        public string? Address { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        // MÜŞTERİ DURUMU
        [MaxLength(50)]
        public string Status { get; set; } = "Aktif";

        // İLK POTANSİYEL MÜŞTERİ KAYDININ TARİHİ
        public DateTime ProspectCreatedAt { get; set; }

        // MÜŞTERİYE DÖNÜŞTÜRÜLME TARİHİ
        public DateTime ConvertedAt { get; set; } = DateTime.Now;

        // SON GÖRÜŞME
        public DateTime? LastContactDate { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}