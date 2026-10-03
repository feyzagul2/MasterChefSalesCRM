using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public class CampaignsController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
