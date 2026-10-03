using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Opportunity
    {
        public int Id { get; set; }

        // Fırsatın bağlı olduğu potansiyel müşteri
        public int? ProspectId { get; set; }

        public Prospect? Prospect { get; set; }

        // Müşteriye dönüştüyse bağlantıyı korumak için
        public int? CustomerId { get; set; }

        public Customer? Customer { get; set; }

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

        // İlgileniyor, Fiyat İstiyor, Teklif İstiyor,
        // Numune İstiyor, Siparişe Hazır, Kazanıldı, Kaybedildi
        [Required]
        [MaxLength(50)]
        public string Stage { get; set; } = "İlgileniyor";

        // Beklenen satış tutarı
        public decimal? EstimatedAmount { get; set; }

        // Bir sonraki yapılacak işlem
        [MaxLength(250)]
        public string? NextAction { get; set; }

        public DateTime? NextActionDate { get; set; }

        [MaxLength(150)]
        public string? ResponsiblePerson { get; set; }

        [MaxLength(2000)]
        public string? Notes { get; set; }

        // Kaybedilen fırsatlarda neden saklanacak
        [MaxLength(500)]
        public string? LostReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public DateTime? ClosedAt { get; set; }
    }
}