using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Offer
    {
        public int Id { get; set; }

        // Teklif numarası
        [MaxLength(50)]
        public string OfferNumber { get; set; } = string.Empty;

        // Teklif bir satış fırsatından geldiyse
        public int? OpportunityId { get; set; }
        public Opportunity? Opportunity { get; set; }

        // Potansiyel müşteriye de teklif verilebilir
        public int? ProspectId { get; set; }
        public Prospect? Prospect { get; set; }

        // Mevcut müşteriye teklif verilebilir
        public int? CustomerId { get; set; }
        public Customer? Customer { get; set; }

        // Firma bilgileri teklif üzerinde ayrıca saklanır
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

        [MaxLength(150)]
        public string? ResponsiblePerson { get; set; }

        // Teklif durumu
        [MaxLength(50)]
        public string Status { get; set; } = "Taslak";

        // Tutarlar
        public decimal SubTotal { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal VatAmount { get; set; }

        public decimal TotalAmount { get; set; }

        // Teklif geçerlilik tarihi
        public DateTime? ValidUntil { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }

        // CRM'de teklifi hazırlayan kişi
        [MaxLength(150)]
        public string? SalesRepresentative { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? SentAt { get; set; }

        public DateTime? AcceptedAt { get; set; }

        public DateTime? RejectedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}