# Unleashed Sales Shipment - Batch Allocation Test

A self-contained C# (.NET 9) console application demonstrating the correct API flow for
creating a Sales Shipment with batch number allocation via the Unleashed REST API.

---

## Overview

Unleashed requires a specific sequence when creating a dispatched shipment with batch
allocations. The application executes the following steps:

1. **GET** the Sales Order to retrieve line details and the order Guid
2. **POST** a new Sales Shipment in `Parked` status (without batch numbers)
3. **PUT** the complete shipment payload with batch allocations applied, setting status to `Dispatched`

The `serialBatch=true` query parameter is required on both the POST and PUT requests.
Without it, Unleashed will accept the request but silently discard any batch number data.

---

## Prerequisites

- .NET 9 SDK
- Unleashed account with API access enabled
- API credentials (API ID and API Key) from your Unleashed account settings
- A Sales Order in `Placed` status with at least one batch-tracked product line

---

## Configuration

All configuration is held in `appsettings.json`. Replace the placeholder values before running.

```json
{
  "Unleashed": {
    "ApiId":   "YOUR_API_ID",
    "ApiKey":  "YOUR_API_KEY",
  },
  "Shipment": {
    "SalesOrderNumber": "YOUR_SALES_ORDER_NUMBER",
    "BatchAllocations": {
      "YOUR_PRODUCT_CODE": [
        {
          "Number":   "YOUR_BATCH_NUMBER",
          "Quantity": 0
        }
      ]
    }
  }
}
```

`BatchAllocations` is keyed by `ProductCode`. Multiple batch entries per product are
supported if stock is split across batches:

```json
"BatchAllocations": {
  "PRODUCT-A": [
    { "Number": "BATCH-001", "Quantity": 10 }
  ],
  "PRODUCT-B": [
    { "Number": "BATCH-002", "Quantity": 5 },
    { "Number": "BATCH-003", "Quantity": 5 }
  ]
}
```

---

## Running the Application

Open the solution in JetBrains Rider (or Visual Studio) and run the project directly,
or from the command line:

```bash
cd UnleashedShipmentTest
dotnet run
```

All output is written to the console with a timestamp prefix. Request and response bodies
are logged in full to assist with debugging.

---

## Project Structure

```
UnleashedShipmentTest/
  Configuration/
    Settings.cs               — Typed settings records bound from appsettings.json
  Models/
    UnleashedModels.cs        — Immutable record types for all API request and response shapes
  appsettings.json            — Configuration file (credentials and shipment details go here)
  DispatchService.cs          — Orchestrates the three-step dispatch flow
  IUnleashedApiClient.cs      — Interface for the Unleashed API client
  UnleashedApiClient.cs       — HTTP client with HMAC-SHA256 signing
  UnleashedApiException.cs    — Typed exception for non-success API responses
  Program.cs                  — Composition root: configuration, DI setup, entry point
```

---

## API Notes

**PUT requires the complete payload.** Unleashed does not support PATCH. Any field omitted
from a PUT request will be cleared on the existing record. The application always rebuilds
the full shipment payload from the original Sales Order data to prevent data loss.

**Batch numbers must be null on the initial POST**, not an empty array. Passing `[]` can
cause validation errors depending on the API version. The application sets `BatchNumbers`
to `null` on the Parked create and only populates it on the subsequent PUT.

**`serialBatch=true` must be included and signed.** The Unleashed HMAC signature is
computed over the query string. The parameter must be part of the signed string — appending
it to the URL without signing will result in a 403 Forbidden response.

---

## Sandbox vs Production

The API endpoint is always `https://api.unleashedsoftware.com`. Whether the request
is routed to your sandbox or production account is determined by the API ID and Key you
supply. Use your sandbox credentials to test and your production credentials to go live —
no other configuration change is required.
