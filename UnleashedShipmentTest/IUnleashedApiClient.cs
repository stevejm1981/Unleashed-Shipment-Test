using UnleashedShipmentTest.Models;

namespace UnleashedShipmentTest;

public interface IUnleashedApiClient
{
    Task<SalesOrder?> GetSalesOrderAsync(string orderNumber, CancellationToken ct = default);

    Task<SalesShipment?> CreateShipmentParkedAsync(SalesShipmentRequest request, CancellationToken ct = default);

    Task<SalesShipment?> UpdateShipmentAsync(string shipmentGuid, SalesShipmentRequest request, CancellationToken ct = default);
}
