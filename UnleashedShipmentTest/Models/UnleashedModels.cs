using System.Text.Json.Serialization;

namespace UnleashedShipmentTest.Models;

// ─── Shared ───────────────────────────────────────────────────────────────────

public record UnleashedProduct(
    [property: JsonPropertyName("ProductCode")]        string? ProductCode,
    [property: JsonPropertyName("ProductDescription")] string? ProductDescription);

// ─── Sales Order (GET) ────────────────────────────────────────────────────────

public record SalesOrderResponse(
    [property: JsonPropertyName("Pagination")] Pagination?        Pagination,
    [property: JsonPropertyName("Items")]      List<SalesOrder>?  Items);

public record Pagination(
    [property: JsonPropertyName("NumberOfItems")]  int NumberOfItems,
    [property: JsonPropertyName("PageSize")]       int PageSize,
    [property: JsonPropertyName("PageNumber")]     int PageNumber,
    [property: JsonPropertyName("NumberOfPages")]  int NumberOfPages);

public record SalesOrder(
    [property: JsonPropertyName("Guid")]            string?             Guid,
    [property: JsonPropertyName("OrderNumber")]     string?             OrderNumber,
    [property: JsonPropertyName("OrderStatus")]     string?             OrderStatus,
    [property: JsonPropertyName("SalesOrderLines")] List<SalesOrderLine>? SalesOrderLines);

public record SalesOrderLine(
    [property: JsonPropertyName("Guid")]          string?          Guid,
    [property: JsonPropertyName("LineNumber")]    int              LineNumber,
    [property: JsonPropertyName("Product")]       UnleashedProduct? Product,
    [property: JsonPropertyName("OrderQuantity")] decimal          OrderQuantity);

// ─── Sales Shipment (POST / PUT request) ──────────────────────────────────────

public record SalesShipmentRequest(
    [property: JsonPropertyName("Guid")]               string?                  Guid,
    [property: JsonPropertyName("OrderNumber")]        string?                  OrderNumber,
    [property: JsonPropertyName("OrderGuid")]          string?                  OrderGuid,
    [property: JsonPropertyName("ShipmentStatus")]     string?                  ShipmentStatus,
    [property: JsonPropertyName("SalesShipmentLines")] List<SalesShipmentLine>? SalesShipmentLines);

public record SalesShipmentLine(
    [property: JsonPropertyName("Guid")]                string?            Guid,
    [property: JsonPropertyName("SalesOrderLineNumber")] int               SalesOrderLineNumber,
    [property: JsonPropertyName("Product")]             UnleashedProduct?  Product,
    [property: JsonPropertyName("ShipmentQty")]         decimal            ShipmentQty,
    [property: JsonPropertyName("BatchNumbers")]        List<BatchNumber>? BatchNumbers);

public record BatchNumber(
    [property: JsonPropertyName("Number")]   string? Number,
    [property: JsonPropertyName("Quantity")] decimal Quantity);

// ─── Sales Shipment (GET response) ────────────────────────────────────────────

public record SalesShipmentResponse(
    [property: JsonPropertyName("Pagination")] Pagination?           Pagination,
    [property: JsonPropertyName("Items")]      List<SalesShipment>?  Items);

public record SalesShipment(
    [property: JsonPropertyName("Guid")]               string?                  Guid,
    [property: JsonPropertyName("ShipmentNumber")]     string?                  ShipmentNumber,
    [property: JsonPropertyName("ShipmentStatus")]     string?                  ShipmentStatus,
    [property: JsonPropertyName("OrderNumber")]        string?                  OrderNumber,
    [property: JsonPropertyName("OrderGuid")]          string?                  OrderGuid,
    [property: JsonPropertyName("SalesShipmentLines")] List<SalesShipmentLine>? SalesShipmentLines);
