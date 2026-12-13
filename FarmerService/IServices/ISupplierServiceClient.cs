using FarmerService.DTOs;

namespace FarmerService.IServices;

/// <summary>Talks to the Supplier service.</summary>
public interface ISupplierServiceClient
{
    /// <summary>Announce a new supply request so suppliers in the region can quote.</summary>
    Task<ServiceCallResult> NotifyNewRequestAsync(SupplierNewRequestPayload payload, CancellationToken cancellationToken = default);

    /// <summary>Tell the supplier the farmer confirmed an order.</summary>
    Task<ServiceCallResult> NotifyOrderConfirmedAsync(SupplierOrderPayload payload, CancellationToken cancellationToken = default);

    /// <summary>Tell the supplier the farmer cancelled an order.</summary>
    Task<ServiceCallResult> NotifyOrderCancelledAsync(SupplierOrderCancelledPayload payload, CancellationToken cancellationToken = default);
}
