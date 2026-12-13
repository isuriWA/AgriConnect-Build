using FarmerService.DTOs;

namespace FarmerService.IServices;

/// <summary>Outcome of a call to another service. A failure never throws; the caller decides what to do.</summary>
public record ServiceCallResult(bool Success, string? Error);

/// <summary>Outcome of a call that returns data.</summary>
public record ServiceCallResult<T>(bool Success, T? Data, string? Error);

/// <summary>Talks to the Officer service.</summary>
public interface IOfficerServiceClient
{
    /// <summary>Forward a supply request for verification. A request that was already forwarded counts as success.</summary>
    Task<ServiceCallResult> ForwardRequestAsync(ForwardRequestPayload payload, CancellationToken cancellationToken = default);

    Task<ServiceCallResult<OfficerVerificationStatusDto>> GetVerificationStatusAsync(
        int sourceRequestId, CancellationToken cancellationToken = default);

    Task<ServiceCallResult<IReadOnlyList<OfficerRecommendationDto>>> GetRecommendationsAsync(
        int farmerId, CancellationToken cancellationToken = default);
}
