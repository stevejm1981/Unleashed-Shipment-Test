using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UnleashedShipmentTest;
using UnleashedShipmentTest.Configuration;

// ─── Configuration ────────────────────────────────────────────────────────────

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var unleashedSettings = configuration.GetSection("Unleashed").Get<UnleashedSettings>()
    ?? throw new InvalidOperationException("Unleashed configuration section is missing from appsettings.json.");

var shipmentSettings = configuration.GetSection("Shipment").Get<ShipmentSettings>()
    ?? throw new InvalidOperationException("Shipment configuration section is missing from appsettings.json.");

// ─── Placeholder validation ───────────────────────────────────────────────────

if (unleashedSettings.ApiId == "YOUR_API_ID" || unleashedSettings.ApiKey == "YOUR_API_KEY")
    throw new InvalidOperationException("API credentials have not been set. Update the Unleashed section in appsettings.json before running.");

if (shipmentSettings.SalesOrderNumber == "YOUR_SALES_ORDER_NUMBER")
    throw new InvalidOperationException("Sales order number has not been set. Update the Shipment section in appsettings.json before running.");

if (shipmentSettings.BatchAllocations.ContainsKey("YOUR_PRODUCT_CODE"))
    throw new InvalidOperationException("Batch allocations have not been configured. Update the Shipment section in appsettings.json before running.");

// ─── Services ─────────────────────────────────────────────────────────────────

var services = new ServiceCollection();

services
    .AddHttpClient(nameof(UnleashedApiClient), client =>
    {
        client.BaseAddress = new Uri("https://api.unleashedsoftware.com");
        client.DefaultRequestHeaders.Add("api-auth-id", unleashedSettings.ApiId);
        client.DefaultRequestHeaders.Add("Accept", "application/json");
    });

services.AddSingleton<IUnleashedApiClient>(sp =>
    new UnleashedApiClient(sp.GetRequiredService<IHttpClientFactory>(), unleashedSettings.ApiKey));

services.AddSingleton<DispatchService>();

var serviceProvider = services.BuildServiceProvider();

// ─── Run ──────────────────────────────────────────────────────────────────────

using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));

try
{
    var dispatchService = serviceProvider.GetRequiredService<DispatchService>();
    await dispatchService.RunAsync(shipmentSettings.SalesOrderNumber, shipmentSettings.BatchAllocations, cts.Token);
}
catch (Exception ex)
{
    Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR: {ex.Message}");
    Environment.Exit(1);
}
