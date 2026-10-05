using MasterChefSalesCRM.Services;
using Microsoft.AspNetCore.Mvc;

namespace MasterChefSalesCRM.Controllers;

public sealed class WooCommerceController
    : Controller
{
    private readonly WooCommerceService
        _wooCommerceService;

    private readonly WooCommerceSyncService
        _syncService;

    private readonly IWebHostEnvironment
        _environment;

    public WooCommerceController(
        WooCommerceService wooCommerceService,
        WooCommerceSyncService syncService,
        IWebHostEnvironment environment)
    {
        _wooCommerceService =
            wooCommerceService;

        _syncService =
            syncService;

        _environment =
            environment;
    }

    [HttpGet]
    public async Task<IActionResult> Test(
        CancellationToken cancellationToken)
    {
        var result =
            await _wooCommerceService
                .TestConnectionAsync(
                    cancellationToken);

        return Json(result);
    }

    [HttpGet]
    public async Task<IActionResult> Sync(
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }

        var result =
            await _syncService.SyncAsync(
                cancellationToken);

        return Json(result);
    }
}
