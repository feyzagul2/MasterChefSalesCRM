using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public class SettingsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
