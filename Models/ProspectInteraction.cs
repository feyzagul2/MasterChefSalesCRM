using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class ProspectInteraction
    {
        public int Id { get; set; }

        // HANGİ POTANSİYEL MÜŞTERİYLE GÖRÜŞÜLDÜ
        [Required]
        public int ProspectId { get; set; }

        public Prospect? Prospect { get; set; }


        // GÖRÜŞME TARİHİ
        [Required]
        public DateTime InteractionDate { get; set; } = DateTime.Now;


        // GÖRÜŞME TÜRÜ
        [Required]
        [MaxLength(50)]
        public string InteractionType { get; set; } = "Telefon";


        // GÖRÜŞME SONUCU
        [Required]
        [MaxLength(100)]
        public string Result { get; set; } = string.Empty;


        // GÖRÜŞMEYİ YAPAN KİŞİ
        [MaxLength(150)]
        public string? ResponsiblePerson { get; set; }


        // GÖRÜŞME NOTU
        [MaxLength(2000)]
        public string? Notes { get; set; }


        // SONRAKİ TAKİP TARİHİ
        public DateTime? NextFollowUpDate { get; set; }


        // KAYDIN OLUŞTURULDUĞU TARİH
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}