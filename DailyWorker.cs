public sealed class DailyWorker(AnnouncementMonitor monitor, IConfiguration config,
    IHostApplicationLifetime lifetime, ILogger<DailyWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var once = config.GetValue("Monitor:Once", false);
        var time = TimeOnly.ParseExact(config["Monitor:DailyTime"] ?? "09:00", "HH:mm");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        while (!stoppingToken.IsCancellationRequested)
        {
            var failed = false;
            try
            {
                await monitor.CheckAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                failed = true;
                logger.LogError(ex, "Duyuru kontrolü başarısız oldu.");
            }

            if (once)
            {
                Environment.ExitCode = failed ? 1 : 0;
                lifetime.StopApplication();
                return;
            }

            var now = DateTimeOffset.UtcNow;
            var local = TimeZoneInfo.ConvertTime(now, zone);
            var next = DateOnly.FromDateTime(local.DateTime).ToDateTime(time);
            if (next <= local.DateTime)
                next = next.AddDays(1);
            var delay = TimeZoneInfo.ConvertTimeToUtc(next, zone) - now.UtcDateTime;
            await Task.Delay(failed && delay > TimeSpan.FromMinutes(15)
                ? TimeSpan.FromMinutes(15) : delay, stoppingToken);
        }
    }
}
