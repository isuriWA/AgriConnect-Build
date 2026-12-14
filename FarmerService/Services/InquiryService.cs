using FarmerService.Data;
using FarmerService.DTOs;
using FarmerService.Entities;
using FarmerService.IServices;
using Microsoft.EntityFrameworkCore;

namespace FarmerService.Services;

/// <summary>Buyers and suppliers contacting farmers about crop listings, and the farmer's replies.</summary>
public class InquiryService : IInquiryService
{
    private readonly FarmerDbContext _db;

    public InquiryService(FarmerDbContext db)
    {
        _db = db;
    }

    public async Task<InquiryResponseDto> CreateAsync(int listingId, CreateInquiryDto dto)
    {
        var listing = await _db.CropListings.FindAsync(listingId)
            ?? throw new KeyNotFoundException($"Crop listing {listingId} was not found.");

        if (listing.Status != ListingStatus.Active)
            throw new InvalidOperationException($"This listing is {listing.Status} and is not taking inquiries.");

        if (string.IsNullOrWhiteSpace(dto.InquirerEmail) && string.IsNullOrWhiteSpace(dto.InquirerPhone))
            throw new InvalidOperationException("Give an email address or a phone number so the farmer can reply.");

        var inquiry = new BuyerInquiry
        {
            CropListingId = listing.Id,
            CropListing = listing,
            InquirerType = dto.InquirerType,
            InquirerName = dto.InquirerName.Trim(),
            InquirerEmail = string.IsNullOrWhiteSpace(dto.InquirerEmail) ? null : dto.InquirerEmail.Trim().ToLowerInvariant(),
            InquirerPhone = string.IsNullOrWhiteSpace(dto.InquirerPhone) ? null : dto.InquirerPhone.Trim(),
            Message = dto.Message.Trim(),
            OfferedPrice = dto.OfferedPrice
        };

        _db.BuyerInquiries.Add(inquiry);
        await _db.SaveChangesAsync();

        return ToDto(inquiry);
    }

    public async Task<IEnumerable<InquiryResponseDto>> GetForFarmerAsync(int farmerId, int? listingId, InquiryStatus? status)
    {
        var query = _db.BuyerInquiries.AsNoTracking()
            .Include(i => i.CropListing)
            .Where(i => i.CropListing!.FarmerId == farmerId);

        if (listingId.HasValue) query = query.Where(i => i.CropListingId == listingId.Value);
        if (status.HasValue) query = query.Where(i => i.Status == status.Value);

        var items = await query.OrderByDescending(i => i.CreatedAt).ToListAsync();
        return items.Select(ToDto);
    }

    public async Task<InquiryResponseDto> GetByIdAsync(int id, int farmerId) =>
        ToDto(await LoadOwnedAsync(id, farmerId));

    public async Task<InquiryResponseDto> MarkReadAsync(int id, int farmerId)
    {
        var inquiry = await LoadOwnedAsync(id, farmerId);

        if (inquiry.Status == InquiryStatus.New)
        {
            inquiry.Status = InquiryStatus.Read;
            await _db.SaveChangesAsync();
        }

        return ToDto(inquiry);
    }

    public async Task<InquiryResponseDto> ReplyAsync(int id, int farmerId, ReplyInquiryDto dto)
    {
        var inquiry = await LoadOwnedAsync(id, farmerId);

        inquiry.FarmerReply = dto.Reply.Trim();
        inquiry.RepliedAt = DateTime.UtcNow;
        inquiry.Status = InquiryStatus.Replied;

        await _db.SaveChangesAsync();
        return ToDto(inquiry);
    }

    private async Task<BuyerInquiry> LoadOwnedAsync(int id, int farmerId)
    {
        var inquiry = await _db.BuyerInquiries.Include(i => i.CropListing).FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new KeyNotFoundException($"Inquiry {id} was not found.");

        if (inquiry.CropListing!.FarmerId != farmerId)
            throw new ForbiddenException("This inquiry was sent to another farmer.");

        return inquiry;
    }

    private static InquiryResponseDto ToDto(BuyerInquiry i) =>
        new(i.Id, i.CropListingId, i.CropListing?.CropName ?? string.Empty, i.InquirerType, i.InquirerName,
            i.InquirerEmail, i.InquirerPhone, i.Message, i.OfferedPrice, i.Status,
            i.FarmerReply, i.RepliedAt, i.CreatedAt);
}
