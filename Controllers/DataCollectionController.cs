using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public class DataCollectionController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
