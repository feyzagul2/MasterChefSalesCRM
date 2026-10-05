using Microsoft.EntityFrameworkCore;
using MasterChefSalesCRM.Services;
using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public sealed class OsmImportController : Controller
{
    private readonly OsmPbfBusinessImportService
        _importService;

    private readonly IWebHostEnvironment
        _environment;

    public OsmImportController(
        OsmPbfBusinessImportService importService,
        IWebHostEnvironment environment)
    {
        _importService =
            importService;

        _environment =
            environment;
    }

    [HttpGet]
    public async Task<IActionResult> Turkey(
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var filePath =
            Path.Combine(
                _environment.ContentRootPath,
                "Imports",
                "OSM",
                "turkey-latest.osm.pbf");

        var result =
            await _importService
                .ImportCigKofteAsync(
                    filePath,
                    cancellationToken);

        return Json(result);
    }
}


