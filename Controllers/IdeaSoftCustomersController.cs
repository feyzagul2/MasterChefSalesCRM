using MasterChefSalesCRM.Services;
using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public sealed class IdeaSoftCustomersController
    : Controller
{
    private readonly IdeaSoftCustomerImportService
        _importService;

    private readonly IWebHostEnvironment
        _environment;

    public IdeaSoftCustomersController(
        IdeaSoftCustomerImportService importService,
        IWebHostEnvironment environment)
    {
        _importService =
            importService;

        _environment =
            environment;
    }

    [HttpGet]
    public async Task<IActionResult> Import(
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var filePath =
            Path.Combine(
                _environment.ContentRootPath,
                "Imports",
                "ideasoft-members.xlsx");

        var result =
            await _importService.ImportAsync(
                filePath,
                cancellationToken);

        return Json(result);
    }
}
