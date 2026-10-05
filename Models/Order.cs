using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MasterChefSalesCRM.Models
{
    public class Order
    {
        public int Id { get; set; }

        // --------------------------------------------------
        // IDEASOFT / TEMEL SIPARIS
        // --------------------------------------------------

        public long? IdeaSoftOrderId { get; set; }

        [MaxLength(100)]
        public string? ReferenceNo { get; set; }

        [NotMapped]
        public string? OrderNumber
        {
            get => ReferenceNo;
            set => ReferenceNo = value;
        }

        [Required]
        public int CustomerId { get; set; }

        public Customer? Customer { get; set; }

        [Required]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        [MaxLength(100)]
        public string Status { get; set; } = "Yeni";

        [MaxLength(50)]
        public string PaymentStatus { get; set; } = "Bilinmiyor";

        [MaxLength(100)]
        public string? PaymentTerm { get; set; }

        public decimal TotalAmount { get; set; }

        public decimal RefundAmount { get; set; }

        // Gerçek net ciro
        public decimal NetAmount { get; set; }

        [MaxLength(20)]
        public string Currency { get; set; } = "TL";

        [MaxLength(100)]
        public string? PaymentType { get; set; }

        [MaxLength(150)]
        public string? BankName { get; set; }

        public int? Installment { get; set; }

        public decimal ExtraTaxAmount { get; set; }

        public decimal CashOnDeliveryFee { get; set; }

        public decimal GiftWrapFee { get; set; }


        // --------------------------------------------------
        // CRM KARGO TAKIP
        // --------------------------------------------------

        [MaxLength(100)]
        public string? ShippingCompany { get; set; }

        [MaxLength(100)]
        public string? TrackingNumber { get; set; }

        public decimal? ShippingDesi { get; set; }

        [MaxLength(50)]
        public string? ShippingStatus { get; set; }

        public decimal? ShippingCost { get; set; }

        public DateTime? ShippedAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        // CRM sipariş notu.
        // Remote migration bu alanı fiziksel kolon olarak ekledi.
        [MaxLength(2000)]
        public string? Notes { get; set; }


        // --------------------------------------------------
        // IDEASOFT KARGO ALANLARI
        // --------------------------------------------------

        [MaxLength(150)]
        public string? CargoNumber { get; set; }

        [MaxLength(150)]
        public string? CargoProvider { get; set; }

        [MaxLength(150)]
        public string? CargoCompany { get; set; }


        // --------------------------------------------------
        // FATURA
        // --------------------------------------------------

        [MaxLength(250)]
        public string? BillingName { get; set; }

        [MaxLength(100)]
        public string? BillingCountry { get; set; }

        [MaxLength(100)]
        public string? BillingCity { get; set; }

        [MaxLength(100)]
        public string? BillingDistrict { get; set; }

        [MaxLength(1000)]
        public string? BillingAddress { get; set; }

        [MaxLength(50)]
        public string? BillingPhone { get; set; }

        [MaxLength(50)]
        public string? BillingMobile { get; set; }

        [MaxLength(100)]
        public string? BillingTaxNumber { get; set; }

        [MaxLength(150)]
        public string? BillingTaxOffice { get; set; }


        // --------------------------------------------------
        // TESLIMAT
        // --------------------------------------------------

        [MaxLength(250)]
        public string? ShippingName { get; set; }

        [MaxLength(100)]
        public string? ShippingCountry { get; set; }

        [MaxLength(100)]
        public string? ShippingCity { get; set; }

        [MaxLength(100)]
        public string? ShippingDistrict { get; set; }

        [MaxLength(1000)]
        public string? ShippingAddress { get; set; }

        [MaxLength(50)]
        public string? ShippingPhone { get; set; }

        [MaxLength(50)]
        public string? ShippingMobile { get; set; }


        // --------------------------------------------------
        // IDEASOFT EK BILGI
        // --------------------------------------------------

        [MaxLength(2000)]
        public string? OrderNote { get; set; }

        public DateTime? DeliveryDate { get; set; }

        [MaxLength(50)]
        public string Source { get; set; } = "CRM";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }
    }
}
