using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class Order
    {
        public int Id { get; set; }

        // SİPARİŞİN BAĞLI OLDUĞU MÜŞTERİ
        [Required]
        public int CustomerId { get; set; }

        public Customer? Customer { get; set; }


        // SİPARİŞ TARİHİ
        [Required]
        public DateTime OrderDate { get; set; } = DateTime.Now;


        // SİPARİŞ NUMARASI
        [MaxLength(50)]
        public string? OrderNumber { get; set; }


        // SİPARİŞ DURUMU
        [MaxLength(50)]
        public string Status { get; set; } = "Yeni";


        // ÖDEME DURUMU
        [MaxLength(50)]
        public string PaymentStatus { get; set; } = "Bekliyor";


        // VADE / ÖDEME ŞEKLİ
        [MaxLength(100)]
        public string? PaymentTerm { get; set; }


        // SİPARİŞ TOPLAM TUTARI
        public decimal TotalAmount { get; set; }


        // SİPARİŞ NOTU
        [MaxLength(2000)]
        public string? Notes { get; set; }


        // KAYDI OLUŞTURAN PERSONEL
        [MaxLength(150)]
        public string? ResponsiblePerson { get; set; }


        // KAYIT TARİHİ
        public DateTime CreatedAt { get; set; } = DateTime.Now;


        // SON GÜNCELLEME
        public DateTime? UpdatedAt { get; set; }
    }
}