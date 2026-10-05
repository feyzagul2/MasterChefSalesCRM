using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Prospect
    {
        public int Id { get; set; }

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

        [MaxLength(200)]
        public string? Email { get; set; }

        [MaxLength(500)]
        public string? Website { get; set; }

        [MaxLength(100)]
        public string Source { get; set; } = "CRM";

        [MaxLength(50)]
        public string Status { get; set; } = "Yeni";

        [MaxLength(150)]
        public string? ResponsiblePerson { get; set; }

        public DateTime? LastContactDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        [MaxLength(500)]
        public string? Address { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }
    }
}
