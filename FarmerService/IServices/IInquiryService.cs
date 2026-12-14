using FarmerService.DTOs;
using FarmerService.Entities;

namespace FarmerService.IServices;

public interface IInquiryService
{
    /// <summary>A buyer or supplier contacts the farmer about a listing (X-Api-Key).</summary>
    Task<InquiryResponseDto> CreateAsync(int listingId, CreateInquiryDto dto);

    Task<IEnumerable<InquiryResponseDto>> GetForFarmerAsync(int farmerId, int? listingId, InquiryStatus? status);
    Task<InquiryResponseDto> GetByIdAsync(int id, int farmerId);
    Task<InquiryResponseDto> MarkReadAsync(int id, int farmerId);
    Task<InquiryResponseDto> ReplyAsync(int id, int farmerId, ReplyInquiryDto dto);
}
