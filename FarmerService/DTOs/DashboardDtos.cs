using FarmerService.Entities;

namespace FarmerService.DTOs;

public record SupplyRequestStatsDto(
    int Total,
    int Submitted,
    int UnderVerification,
    int Approved,
    int Rejected,
    int OrderConfirmed,
    int Cancelled,
    int FailedToSend);

public record OrderStatsDto(
    int Total,
    int Confirmed,
    int InTransit,
    int Delivered,
    int Cancelled,
    decimal TotalValue);

public record ListingStatsDto(
    int Total,
    int Active,
    int Sold,
    int Withdrawn,
    int NewInquiries,
    decimal ActiveListingsValue);

public record RequestSummaryDto(
    int Id,
    string ReferenceNumber,
    string ItemName,
    decimal Quantity,
    SupplyRequestStatus Status,
    DateTime PreferredDate,
    int QuotationCount);

public record OrderSummaryDto(
    int Id,
    string OrderNumber,
    string ItemName,
    string SupplierName,
    decimal TotalPrice,
    OrderStatus Status,
    DateTime ExpectedDeliveryDate);

/// <summary>Everything the farmer dashboard screen needs in a single call.</summary>
public record FarmerDashboardResponseDto(
    int FarmerId,
    string FarmerName,
    string Region,
    SupplyRequestStatsDto Requests,
    OrderStatsDto Orders,
    ListingStatsDto Listings,
    IReadOnlyList<RequestSummaryDto> ActionNeeded,
    IReadOnlyList<OrderSummaryDto> ActiveOrders,
    bool RecommendationsAvailable,
    IReadOnlyList<OfficerRecommendationDto> LatestRecommendations);

/// <summary>Platform-wide numbers for the Admin service's monitoring and analytics.</summary>
public record PlatformSummaryDto(
    int TotalFarmers,
    int ActiveFarmers,
    int NewFarmersLast30Days,
    int TotalSupplyRequests,
    int PendingVerification,
    int Approved,
    int Rejected,
    int TotalOrders,
    int OrdersDelivered,
    decimal TotalOrderValue,
    int TotalListings,
    int ActiveListings,
    int TotalInquiries,
    int FailedOfficerSyncs,
    int FailedSupplierSyncs);
