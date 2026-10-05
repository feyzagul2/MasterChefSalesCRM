using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Customer
    {
        public int Id { get; set; }
        // IDEASOFT
        public int? IdeaSoftMemberId { get; set; }

        [MaxLength(200)]
        public string? Email { get; set; }

        [MaxLength(100)]
        public string? IdeaSoftMemberGroup { get; set; }

        public DateTime? IdeaSoftRegisteredAt { get; set; }

        public DateTime? IdeaSoftLastLoginAt { get; set; }

        public decimal IdeaSoftPoints { get; set; }

        public bool PhonePermission { get; set; }

        public bool SmsPermission { get; set; }

        public bool EmailPermission { get; set; }

        public bool KvkkApproved { get; set; }

        // IdeaSoft Excel'inde WhatsApp'a özel izin olmadığı için
        // bunu otomatik true yapmıyoruz.
        public bool WhatsAppMarketingConsent { get; set; }

        [MaxLength(50)]
        public string Source { get; set; } = "CRM";


        // HANGÄ° POTANSÄ°YEL MÃœÅTERÄ°DEN DÃ–NÃœÅTÃœ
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

        // MÃœÅTERÄ° DURUMU
        [MaxLength(50)]
        public string Status { get; set; } = "Aktif";

        // Ä°LK POTANSÄ°YEL MÃœÅTERÄ° KAYDININ TARÄ°HÄ°
        public DateTime ProspectCreatedAt { get; set; }

        // MÃœÅTERÄ°YE DÃ–NÃœÅTÃœRÃœLME TARÄ°HÄ°
        public DateTime ConvertedAt { get; set; } = DateTime.Now;

        // SON GÃ–RÃœÅME
        public DateTime? LastContactDate { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
