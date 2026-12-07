using Serilog;

var host = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});
var settings = host.Configuration;
var data = Path.GetFullPath(settings["Monitor:DataDirectory"] ?? "data", AppContext.BaseDirectory);
host.Services.AddWindowsService(options => options.ServiceName = "GibEbelgeTakip");
host.Services.AddSerilog(log => log.WriteTo.Console()
    .WriteTo.File(Path.Combine(data, "logs", "monitor-.log"), rollingInterval: RollingInterval.Day));
var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("GibEbelgeTakip/1.0");
host.Services.AddSingleton(httpClient);
host.Services.AddSingleton(new SeenStore(Path.Combine(data,
    settings.GetValue("Monitor:Demo", true) ? "demo-seen.json" : "seen.json")));
host.Services.AddSingleton<AnnouncementMonitor>();
host.Services.AddHostedService<DailyWorker>();
await host.Build().RunAsync();
