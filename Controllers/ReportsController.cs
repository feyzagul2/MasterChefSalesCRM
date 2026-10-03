using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public class ReportsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
