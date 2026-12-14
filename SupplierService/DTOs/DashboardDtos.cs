namespace SupplierService.DTOs;

public record SupplierDashboardDto(
    int OpenRequestsInMyRegions,
    int OpenRequestsNotYetQuoted,
    IReadOnlyDictionary<string, int> QuotationsByStatus,
    IReadOnlyDictionary<string, int> OrdersByStatus,
    int ActiveInventoryItems,
    int LowStockItems,
    decimal StockValue,
    decimal DeliveredRevenue,
    int FailedOfficerSyncs,
    int FailedFarmerSyncs,
    IReadOnlyList<OrderResponseDto> RecentOrders,
    IReadOnlyList<InventoryItemResponseDto> LowStock);
