using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using UnleashedShipmentTest.Models;

namespace UnleashedShipmentTest;

/// <summary>
/// Unleashed REST API client.
///
/// Authentication: HMAC-SHA256 over the query string, base64-encoded.
///   GET  — signed over the filter query string  (e.g. "orderNumber=SO-00001234")
///   POST — signed over the query string          (e.g. "serialBatch=true")
///   PUT  — signed over the query string          (e.g. "serialBatch=true")
///
/// Note: serialBatch=true is required on POST and PUT for batch allocations to be applied.
/// Without it, Unleashed accepts the request but silently discards batch number data.
/// </summary>
public sealed class UnleashedApiClient : IUnleashedApiClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _apiKey;

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public UnleashedApiClient(IHttpClientFactory httpClientFactory, string apiKey)
    {
        _httpClientFactory = httpClientFactory;
        _apiKey            = apiKey;
    }

    // ─── Sales Orders ─────────────────────────────────────────────────────────

    public async Task<SalesOrder?> GetSalesOrderAsync(string orderNumber, CancellationToken ct = default)
    {
        Log($"GET /SalesOrders/1?orderNumber={orderNumber}");

        var queryString = $"orderNumber={Uri.EscapeDataString(orderNumber)}";
        var response    = await SendAsync<SalesOrderResponse>(HttpMethod.Get, "SalesOrders/1", queryString, body: null, ct);

        return response?.Items?.FirstOrDefault();
    }

    // ─── Sales Shipments ──────────────────────────────────────────────────────

    /// <summary>
    /// POST /SalesShipments?serialBatch=true
    /// Shipment Guid is generated client-side and included in the request body.
    /// </summary>
    public async Task<SalesShipment?> CreateShipmentParkedAsync(SalesShipmentRequest request, CancellationToken ct = default)
    {
        var requestWithGuid = request with { Guid = Guid.NewGuid().ToString() };
        Log($"POST /SalesShipments?serialBatch=true (Guid: {requestWithGuid.Guid})");

        return await SendAsync<SalesShipment>(HttpMethod.Post, "SalesShipments", "serialBatch=true", requestWithGuid, ct);
    }

    /// <summary>
    /// PUT /SalesShipments/{guid}?serialBatch=true
    /// Unleashed requires the complete payload — omitted fields will be cleared.
    /// </summary>
    public async Task<SalesShipment?> UpdateShipmentAsync(string shipmentGuid, SalesShipmentRequest request, CancellationToken ct = default)
    {
        Log($"PUT /SalesShipments/{shipmentGuid}?serialBatch=true");

        return await SendAsync<SalesShipment>(HttpMethod.Put, $"SalesShipments/{shipmentGuid}", "serialBatch=true", request, ct);
    }

    // ─── Core send ────────────────────────────────────────────────────────────

    private async Task<TResponse?> SendAsync<TResponse>(
        HttpMethod method,
        string     resource,
        string     queryString,
        object?    body,
        CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient(nameof(UnleashedApiClient));

        var url = string.IsNullOrEmpty(queryString)
            ? resource
            : $"{resource}?{queryString}";

        using var request = new HttpRequestMessage(method, url);

        request.Headers.Add("api-auth-signature", ComputeSignature(queryString));

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, WriteOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            Log("Request body:");
            Log(json);
        }

        using var response = await client.SendAsync(request, ct);
        var responseBody   = await response.Content.ReadAsStringAsync(ct);

        Log($"Response: {(int)response.StatusCode} {response.StatusCode}");
        Log("Response body:");
        Log(responseBody);

        if (!response.IsSuccessStatusCode)
            throw new UnleashedApiException((int)response.StatusCode, responseBody);

        return JsonSerializer.Deserialize<TResponse>(responseBody, ReadOptions);
    }

    // ─── Auth ─────────────────────────────────────────────────────────────────

    private string ComputeSignature(string queryString)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_apiKey));
        var hash       = hmac.ComputeHash(Encoding.UTF8.GetBytes(queryString));
        return Convert.ToBase64String(hash);
    }

    // ─── Logging ──────────────────────────────────────────────────────────────

    private static void Log(string message) =>
        Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
}
