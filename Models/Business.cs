namespace MasterChefSalesCRM.Models;

public class Business
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string City { get; set; } = "";
    public string District { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
    public string Website { get; set; } = "";
    public string Status { get; set; } = "Yeni";
    public string Responsible { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
