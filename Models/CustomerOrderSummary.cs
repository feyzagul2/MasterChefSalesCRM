namespace MasterChefSalesCRM.Models;

public sealed class CustomerOrderSummary
{
    public int CustomerId { get; set; }

    public int OrderCount { get; set; }

    public decimal GrossSpend { get; set; }

    public decimal RefundAmount { get; set; }

    public decimal NetSpend { get; set; }

    public DateTime? FirstOrderDate { get; set; }

    public DateTime? LastOrderDate { get; set; }

    public decimal AverageOrderValue =>
        OrderCount > 0
            ? NetSpend / OrderCount
            : 0m;
}
