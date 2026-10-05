using System.ComponentModel.DataAnnotations;

namespace MasterChefSalesCRM.Models;

public class Business
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = "";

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
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? Website { get; set; }

    // Manuel, API, CSV, dış kaynak vb.
    [MaxLength(100)]
    public string Source { get; set; } = "Manuel";

    // Dış sağlayıcıdaki benzersiz ID varsa burada tutulur.
    [MaxLength(200)]
    public string? ExternalId { get; set; }

    [MaxLength(50)]
    public string Status { get; set; } = "Yeni";

    [MaxLength(150)]
    public string? Responsible { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool IsTransferredToProspect { get; set; }

    public int? ProspectId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }
}
