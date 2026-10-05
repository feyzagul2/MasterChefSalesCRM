using MasterChefSalesCRM.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MasterChefSalesCRM.Controllers;

public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var orders =
            await _context.Orders
                .AsNoTracking()
                .Select(x => new
                {
                    x.CustomerId,
                    x.OrderDate,
                    x.TotalAmount,
                    x.RefundAmount,
                    x.NetAmount,
                    x.Status
                })
                .ToListAsync();

        var totalCustomers =
            await _context.Customers
                .AsNoTracking()
                .CountAsync();

        var totalOrders =
            orders.Count;

        var grossRevenue =
            orders.Sum(x => x.TotalAmount);

        var refundAmount =
            orders.Sum(x => x.RefundAmount);

        // Eski manuel CRM siparişlerinde NetAmount sıfır olabilir.
        var netRevenue =
            orders.Sum(x =>
                x.NetAmount != 0m ||
                x.RefundAmount != 0m
                    ? x.NetAmount
                    : x.TotalAmount);

        var averageOrderValue =
            totalOrders > 0
                ? netRevenue / totalOrders
                : 0m;

        var buyingCustomers =
            orders
                .Select(x => x.CustomerId)
                .Distinct()
                .Count();

        var repeatCustomers =
            orders
                .GroupBy(x => x.CustomerId)
                .Count(x => x.Count() > 1);

        var repeatCustomerRate =
            buyingCustomers > 0
                ? Math.Round(
                    (decimal)repeatCustomers /
                    buyingCustomers * 100m,
                    1)
                : 0m;

        var now = DateTime.Now;

        var thisMonthStart =
            new DateTime(
                now.Year,
                now.Month,
                1);

        var thisMonthOrders =
            orders
                .Where(x =>
                    x.OrderDate >= thisMonthStart)
                .ToList();

        var thisMonthRevenue =
            thisMonthOrders.Sum(x =>
                x.NetAmount != 0m ||
                x.RefundAmount != 0m
                    ? x.NetAmount
                    : x.TotalAmount);

        var monthStarts =
            Enumerable.Range(0, 12)
                .Select(i =>
                    thisMonthStart.AddMonths(i - 11))
                .ToList();

        ViewBag.MonthLabels =
            monthStarts
                .Select(x =>
                    x.ToString("MMM yyyy"))
                .ToArray();

        ViewBag.MonthRevenue =
            monthStarts
                .Select(month =>
                {
                    var end =
                        month.AddMonths(1);

                    return orders
                        .Where(x =>
                            x.OrderDate >= month &&
                            x.OrderDate < end)
                        .Sum(x =>
                            x.NetAmount != 0m ||
                            x.RefundAmount != 0m
                                ? x.NetAmount
                                : x.TotalAmount);
                })
                .ToArray();

        ViewBag.MonthOrders =
            monthStarts
                .Select(month =>
                {
                    var end =
                        month.AddMonths(1);

                    return orders.Count(x =>
                        x.OrderDate >= month &&
                        x.OrderDate < end);
                })
                .ToArray();

        var statusData =
            orders
                .GroupBy(x =>
                    string.IsNullOrWhiteSpace(x.Status)
                        ? "Bilinmiyor"
                        : x.Status)
                .Select(x => new
                {
                    Label = x.Key,
                    Count = x.Count()
                })
                .OrderByDescending(x => x.Count)
                .ToList();

        ViewBag.StatusLabels =
            statusData
                .Select(x => x.Label)
                .ToArray();

        ViewBag.StatusValues =
            statusData
                .Select(x => x.Count)
                .ToArray();

        ViewBag.TotalCustomers =
            totalCustomers;

        ViewBag.BuyingCustomers =
            buyingCustomers;

        ViewBag.TotalOrders =
            totalOrders;

        ViewBag.GrossRevenue =
            grossRevenue;

        ViewBag.RefundAmount =
            refundAmount;

        ViewBag.NetRevenue =
            netRevenue;

        ViewBag.AverageOrderValue =
            averageOrderValue;

        ViewBag.RepeatCustomers =
            repeatCustomers;

        ViewBag.RepeatCustomerRate =
            repeatCustomerRate;

        ViewBag.ThisMonthOrders =
            thisMonthOrders.Count;

        ViewBag.ThisMonthRevenue =
            thisMonthRevenue;

        return View();
    }
}
