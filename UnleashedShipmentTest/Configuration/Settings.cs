using UnleashedShipmentTest.Models;

namespace UnleashedShipmentTest.Configuration;

public sealed record UnleashedSettings
{
    public string ApiId   { get; init; } = string.Empty;
    public string ApiKey  { get; init; } = string.Empty;
    public string BaseUrl { get; init; } = "https://api.unleashedsoftware.com";
}

public sealed record ShipmentSettings
{
    public string SalesOrderNumber { get; init; } = string.Empty;

    /// <summary>
    /// Batch allocations keyed by ProductCode.
    /// Each entry maps to one or more batch numbers with quantities.
    /// </summary>
    public Dictionary<string, List<BatchNumber>> BatchAllocations { get; init; } = [];
}
