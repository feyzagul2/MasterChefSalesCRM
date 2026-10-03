using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        public Order? Order { get; set; }

        [Required]
        public int ProductId { get; set; }

        public Product? Product { get; set; }

        // Sipariş anındaki ürün adını saklarız.
        // Ürünün adı ileride değişse bile eski sipariş değişmez.
        [Required]
        [MaxLength(200)]
        public string ProductName { get; set; } = string.Empty;

        // Örn: 9 KG, 730 GR, 500 ML
        [MaxLength(100)]
        public string? PackageSize { get; set; }

        // Sipariş miktarı
        public decimal Quantity { get; set; }

        // Sipariş verildiği andaki birim satış fiyatı
        public decimal UnitPrice { get; set; }

        // Sipariş anındaki KDV oranı
        public decimal VatRate { get; set; }

        // KDV hariç satır toplamı
        public decimal SubTotal { get; set; }

        // KDV tutarı
        public decimal VatAmount { get; set; }

        // KDV dahil satır toplamı
        public decimal TotalAmount { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}