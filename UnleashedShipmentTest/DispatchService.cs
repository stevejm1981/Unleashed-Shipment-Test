using UnleashedShipmentTest.Models;

namespace UnleashedShipmentTest;

/// <summary>
/// Orchestrates the Sales Shipment batch allocation flow against the Unleashed API.
/// </summary>
public sealed class DispatchService(IUnleashedApiClient apiClient)
{
    /// <summary>
    /// Executes the three-step dispatch flow for the given sales order:
    ///   1. Retrieve the Sales Order
    ///   2. Create a Sales Shipment in Parked status
    ///   3. Apply batch allocations and set status to Dispatched
    /// </summary>
    public async Task RunAsync(
        string salesOrderNumber,
        Dictionary<string, List<BatchNumber>> batchAllocations,
        CancellationToken ct = default)
    {
        Log("---------------------------------------------------");
        Log("  Unleashed Sales Shipment - Batch Allocation Test");
        Log($"  Order: {salesOrderNumber}");
        Log("---------------------------------------------------");

        // Step 1: Retrieve the Sales Order.
        Log($"Step 1/3 - Retrieving Sales Order {salesOrderNumber}...");

        var salesOrder = await apiClient.GetSalesOrderAsync(salesOrderNumber, ct)
            ?? throw new InvalidOperationException($"Sales Order {salesOrderNumber} was not found.");

        if (string.IsNullOrWhiteSpace(salesOrder.Guid) || salesOrder.Guid == "00000000-0000-0000-0000-000000000000")
            throw new InvalidOperationException($"Sales Order {salesOrderNumber} returned an invalid Guid.");

        Log($"         Order Number : {salesOrder.OrderNumber}");
        Log($"         Order Guid   : {salesOrder.Guid}");
        Log($"         Status       : {salesOrder.OrderStatus}");
        Log($"         Lines        : {salesOrder.SalesOrderLines?.Count ?? 0}");

        // Step 2: Create the shipment in Parked status without batch numbers.
        // Batch numbers cannot be applied until the shipment record exists in Unleashed.
        Log("Step 2/3 - Creating Sales Shipment in Parked status...");

        var parkedShipment = await apiClient.CreateShipmentParkedAsync(
            BuildRequest(salesOrder, batchAllocations, shipmentStatus: "Parked", includeBatches: false), ct)
            ?? throw new InvalidOperationException("Shipment creation returned no response.");

        var shipmentGuid = parkedShipment.Guid
            ?? throw new InvalidOperationException("Created shipment returned no Guid.");

        Log($"         Shipment Number : {parkedShipment.ShipmentNumber}");
        Log($"         Shipment Guid   : {shipmentGuid}");
        Log($"         Status          : {parkedShipment.ShipmentStatus}");

        // Step 3: Resubmit the complete payload with batch allocations and set to Dispatched.
        // Unleashed requires the full payload on PUT — omitted fields will be cleared.
        Log("Step 3/3 - Applying batch allocations and setting status to Dispatched...");

        var dispatchedShipment = await apiClient.UpdateShipmentAsync(
            shipmentGuid,
            BuildRequest(salesOrder, batchAllocations, shipmentStatus: "Dispatched", includeBatches: true), ct)
            ?? throw new InvalidOperationException("Shipment update returned no response.");

        Log($"         Shipment Number : {dispatchedShipment.ShipmentNumber}");
        Log($"         Status          : {dispatchedShipment.ShipmentStatus}");

        LogBatchResults(dispatchedShipment, batchAllocations);

        Log("---------------------------------------------------");
        Log("  Dispatch flow completed successfully.");
        Log("---------------------------------------------------");
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    private static SalesShipmentRequest BuildRequest(
        SalesOrder salesOrder,
        Dictionary<string, List<BatchNumber>> batchAllocations,
        string shipmentStatus,
        bool includeBatches) => new SalesShipmentRequest(
        null,
        salesOrder.OrderNumber,
        salesOrder.Guid,
        shipmentStatus,
        BuildShipmentLines(salesOrder, batchAllocations, includeBatches));

    private static List<SalesShipmentLine> BuildShipmentLines(
        SalesOrder salesOrder,
        Dictionary<string, List<BatchNumber>> batchAllocations,
        bool includeBatches) =>
        (salesOrder.SalesOrderLines ?? [])
            .Select(line =>
            {
                batchAllocations.TryGetValue(line.Product?.ProductCode ?? string.Empty, out var batches);

                return new SalesShipmentLine(
                    null,
                    line.LineNumber,
                    line.Product,
                    line.OrderQuantity,
                    includeBatches && batches?.Count > 0 ? [.. batches] : null);
            })
            .ToList();

    private static void LogBatchResults(
        SalesShipment shipment,
        Dictionary<string, List<BatchNumber>> expectedBatches)
    {
        Log("Batch Allocation Results:");

        foreach (var line in shipment.SalesShipmentLines ?? [])
        {
            var productCode = line.Product?.ProductCode ?? "(unknown)";

            if (line.BatchNumbers?.Count > 0)
            {
                foreach (var batch in line.BatchNumbers)
                    Log($"         {productCode} - Batch: {batch.Number}, Qty: {batch.Quantity} [APPLIED]");
            }
            else if (expectedBatches.ContainsKey(productCode))
            {
                Log($"         {productCode} - Batch not applied. BatchNumbers returned null.");
            }
            else
            {
                Log($"         {productCode} - No batch allocation expected for this line.");
            }
        }
    }

    private static void Log(string message) =>
        Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
}
