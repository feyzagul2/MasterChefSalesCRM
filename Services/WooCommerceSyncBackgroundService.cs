namespace MasterChefSalesCRM.Services;

public sealed class WooCommerceSyncBackgroundService
    : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<WooCommerceSyncBackgroundService> _logger;

    public WooCommerceSyncBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<WooCommerceSyncBackgroundService> logger)
    {
        _serviceProvider =
            serviceProvider;

        _logger =
            logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        // Uygulama ilk açıldığında birkaç saniye bekle
        await Task.Delay(
            TimeSpan.FromSeconds(5),
            stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope =
                    _serviceProvider.CreateScope();

                var syncService =
                    scope.ServiceProvider
                        .GetRequiredService<
                            WooCommerceSyncService>();

                await syncService.SyncAsync(
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "WooCommerce otomatik senkronizasyon hatası.");
            }

            // Her 1 dakikada bir kontrol et
            await Task.Delay(
                TimeSpan.FromMinutes(1),
                stoppingToken);
        }
    }
}
