using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.IServices;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

public class DashboardService : IDashboardService
{
    private readonly FarmerDbContext _db;
    private readonly IOfficerServiceClient _officer;

    public DashboardService(FarmerDbContext db, IOfficerServiceClient officer)
    {
        _db = db;
        _officer = officer;
    }

    public async Task<FarmerDashboardResponseDto> GetFarmerDashboardAsync(int farmerId)
    {
        var farmer = await _db.Farmers.AsNoTracking().FirstOrDefaultAsync(f => f.Id == farmerId)
            ?? throw new KeyNotFoundException($"Farmer {farmerId} was not found.");

        // ----- Supply requests -----
        var requests = _db.SupplyRequests.AsNoTracking().Where(r => r.FarmerId == farmerId);

        var requestCounts = await requests
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int RequestsWith(SupplyRequestStatus s) => requestCounts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        var failedToSend = await requests.CountAsync(r =>
            (r.Status == SupplyRequestStatus.Submitted || r.Status == SupplyRequestStatus.UnderVerification)
            && (r.OfficerSyncStatus == SyncStatus.Failed || r.SupplierNotifyStatus == SyncStatus.Failed));

        var requestStats = new SupplyRequestStatsDto(
            requestCounts.Sum(c => c.Count),
            RequestsWith(SupplyRequestStatus.Submitted),
            RequestsWith(SupplyRequestStatus.UnderVerification),
            RequestsWith(SupplyRequestStatus.Approved),
            RequestsWith(SupplyRequestStatus.Rejected),
            RequestsWith(SupplyRequestStatus.OrderConfirmed),
            RequestsWith(SupplyRequestStatus.Cancelled),
            failedToSend);

        // Approved requests the farmer has not yet ordered against
        var actionNeeded = await requests
            .Where(r => r.Status == SupplyRequestStatus.Approved)
            .OrderBy(r => r.PreferredDate)
            .Take(5)
            .Select(r => new RequestSummaryDto(
                r.Id, r.ReferenceNumber, r.ItemName, r.Quantity, r.Status, r.PreferredDate, r.Quotations.Count))
            .ToListAsync();

        // ----- Orders -----
        var orders = _db.Orders.AsNoTracking().Where(o => o.FarmerId == farmerId);

        var orderCounts = await orders
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int OrdersWith(OrderStatus s) => orderCounts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        var orderValue = await orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SumAsync(o => (decimal?)o.TotalPrice) ?? 0m;

        var orderStats = new OrderStatsDto(
            orderCounts.Sum(c => c.Count),
            OrdersWith(OrderStatus.Confirmed),
            OrdersWith(OrderStatus.InTransit),
            OrdersWith(OrderStatus.Delivered),
            OrdersWith(OrderStatus.Cancelled),
            orderValue);

        var activeOrders = await orders
            .Where(o => o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.InTransit)
            .OrderBy(o => o.ExpectedDeliveryDate)
            .Take(5)
            .Select(o => new OrderSummaryDto(
                o.Id, o.OrderNumber, o.ItemName, o.SupplierName, o.TotalPrice, o.Status, o.ExpectedDeliveryDate))
            .ToListAsync();

        // ----- Crop listings and inquiries -----
        var listings = _db.CropListings.AsNoTracking().Where(c => c.FarmerId == farmerId);

        var listingCounts = await listings
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int ListingsWith(ListingStatus s) => listingCounts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

        var newInquiries = await _db.BuyerInquiries.CountAsync(i =>
            i.CropListing!.FarmerId == farmerId && i.Status == InquiryStatus.New);

        var activeValue = await listings
            .Where(c => c.Status == ListingStatus.Active)
            .SumAsync(c => (decimal?)(c.Quantity * c.PricePerUnit)) ?? 0m;

        var listingStats = new ListingStatsDto(
            listingCounts.Sum(c => c.Count),
            ListingsWith(ListingStatus.Active),
            ListingsWith(ListingStatus.Sold),
            ListingsWith(ListingStatus.Withdrawn),
            newInquiries,
            activeValue);

        // ----- Recommendations (live from the Officer service; the dashboard still works if it is down) -----
        var recommendations = await _officer.GetRecommendationsAsync(farmerId);
        var latest = recommendations.Success && recommendations.Data is not null
            ? recommendations.Data.OrderByDescending(r => r.CreatedAt).Take(5).ToList()
            : new List<OfficerRecommendationDto>();

        return new FarmerDashboardResponseDto(
            farmer.Id, farmer.FullName, farmer.Region,
            requestStats, orderStats, listingStats,
            actionNeeded, activeOrders,
            recommendations.Success, latest);
    }

    public async Task<PlatformSummaryDto> GetPlatformSummaryAsync()
    {
        var since = DateTime.UtcNow.AddDays(-30);

        var totalFarmers = await _db.Farmers.CountAsync();
        var activeFarmers = await _db.Farmers.CountAsync(f => f.IsActive);
        var newFarmers = await _db.Farmers.CountAsync(f => f.CreatedAt >= since);

        var totalRequests = await _db.SupplyRequests.CountAsync();
        var pending = await _db.SupplyRequests.CountAsync(r => r.Status == SupplyRequestStatus.UnderVerification);
        var approved = await _db.SupplyRequests.CountAsync(r => r.Status == SupplyRequestStatus.Approved);
        var rejected = await _db.SupplyRequests.CountAsync(r => r.Status == SupplyRequestStatus.Rejected);

        var totalOrders = await _db.Orders.CountAsync();
        var delivered = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Delivered);
        var orderValue = await _db.Orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SumAsync(o => (decimal?)o.TotalPrice) ?? 0m;

        var totalListings = await _db.CropListings.CountAsync();
        var activeListings = await _db.CropListings.CountAsync(c => c.Status == ListingStatus.Active);
        var totalInquiries = await _db.BuyerInquiries.CountAsync();

        var failedOfficer = await _db.SupplyRequests.CountAsync(r =>
            r.OfficerSyncStatus == SyncStatus.Failed && r.Status == SupplyRequestStatus.Submitted);
        var failedSupplier = await _db.Orders.CountAsync(o =>
            o.SupplierSyncStatus == SyncStatus.Failed && o.Status == OrderStatus.Confirmed);

        return new PlatformSummaryDto(
            totalFarmers, activeFarmers, newFarmers,
            totalRequests, pending, approved, rejected,
            totalOrders, delivered, orderValue,
            totalListings, activeListings, totalInquiries,
            failedOfficer, failedSupplier);
    }
}
