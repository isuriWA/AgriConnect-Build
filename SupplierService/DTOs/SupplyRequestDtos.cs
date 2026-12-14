using SupplierService.Entities;

namespace SupplierService.DTOs;

public record SupplyRequestResponseDto(
    int Id, int SourceRequestId, string ReferenceNumber, string FarmerName, string Region, string ItemName,
    decimal Quantity, string Unit, string DeliveryLocation, DateTime PreferredDeliveryDate,
    SupplyRequestStatus Status, DateTime ReceivedAt, int? MyQuotationId);
