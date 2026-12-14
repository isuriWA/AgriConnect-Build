using SupplierService.DTOs;
using SupplierService.Entities;

namespace SupplierService.Extensions;

public static class MappingExtensions
{
    public static SupplierResponseDto ToDto(this Supplier s) => new(
        s.Id, s.CompanyName, s.ContactName, s.Email, s.Phone, s.Address,
        s.Regions.Select(r => r.District).OrderBy(d => d).ToList(),
        s.IsActive, s.CreatedAt, s.LastLoginAt);

    public static InventoryItemResponseDto ToDto(this InventoryItem i) => new(
        i.Id, i.Name, i.Category, i.Unit, i.QuantityInStock, i.UnitPrice, i.ReorderLevel,
        i.QuantityInStock <= i.ReorderLevel, i.IsActive, i.CreatedAt, i.UpdatedAt);

    public static StockMovementResponseDto ToDto(this StockMovement m) => new(
        m.Id, m.InventoryItemId, m.Type, m.QuantityChange, m.BalanceAfter, m.Reason, m.SupplierOrderId, m.CreatedAt);

    public static SupplyRequestResponseDto ToDto(this SupplyRequest r, int? myQuotationId) => new(
        r.Id, r.SourceRequestId, r.ReferenceNumber, r.FarmerName, r.Region, r.ItemName, r.Quantity, r.Unit,
        r.DeliveryLocation, r.PreferredDeliveryDate, r.Status, r.ReceivedAt, myQuotationId);

    public static QuotationResponseDto ToDto(this Quotation q) => new(
        q.Id, q.SupplyRequestId, q.SupplyRequest?.ReferenceNumber ?? string.Empty,
        q.SupplyRequest?.ItemName ?? string.Empty, q.SupplyRequest?.FarmerName ?? string.Empty,
        q.InventoryItemId, q.UnitPrice, q.QuantityOffered, q.UnitPrice * q.QuantityOffered,
        q.EstimatedDeliveryDate, q.Notes, q.Status, q.OfficerSyncStatus, q.OfficerSyncAttempts,
        q.LastSyncError, q.CreatedAt);

    public static OrderResponseDto ToDto(this SupplierOrder o) => new(
        o.Id, o.SourceOrderId, o.SupplyRequestId, o.QuotationId, o.FarmerName, o.ItemName, o.Quantity,
        o.UnitPrice, o.TotalPrice, o.DeliveryLocation, o.ExpectedDeliveryDate, o.Status, o.StatusNote,
        o.FarmerSyncStatus, o.FarmerSyncAttempts, o.LastSyncError, o.CreatedAt, o.UpdatedAt, o.DeliveredAt);
}
