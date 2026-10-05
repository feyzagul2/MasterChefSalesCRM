using MasterChefSalesCRM.Services;
using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public sealed class IdeaSoftOrdersController
    : Controller
{
    private readonly IdeaSoftOrderImportService
        _importService;

    private readonly IWebHostEnvironment
        _environment;

    public IdeaSoftOrdersController(
        IdeaSoftOrderImportService importService,
        IWebHostEnvironment environment)
    {
        _importService = importService;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Import(
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var filePath =
            Path.Combine(
                _environment.ContentRootPath,
                "Imports",
                "ideasoft-orders.xlsx");

        var result =
            await _importService.ImportAsync(
                filePath,
                cancellationToken);

        return Json(result);
    }
}
