using System.Text.Json;
using FarmerService.DTOs;
using FarmerService.IServices;
using FarmerService.Settings;
using Microsoft.Extensions.Options;

namespace FarmerService.Services;

/// <summary>Calls the Officer service. A failure never throws: the result says whether it worked.</summary>
public class OfficerServiceClient : IOfficerServiceClient
{
    private const string ServiceName = "Officer service";

    private readonly HttpClient _http;
    private readonly OfficerServiceOptions _options;
    private readonly ILogger<OfficerServiceClient> _logger;

    public OfficerServiceClient(
        HttpClient http, IOptions<OfficerServiceOptions> options, ILogger<OfficerServiceClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ServiceCallResult> ForwardRequestAsync(
        ForwardRequestPayload payload, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured(out var notConfigured))
            return new ServiceCallResult(false, notConfigured);

        var url = ServiceHttp.BuildUrl(_options.BaseUrl, _options.ForwardPath);
        var response = await ServiceHttp.SendAsync(
            _http, HttpMethod.Post, url, _options.ApiKey, payload, _logger, ServiceName, cancellationToken);

        // 409 = the Officer service already has this request (an earlier attempt got through). That is fine.
        if (response.Success || response.StatusCode == StatusCodes.Status409Conflict)
            return new ServiceCallResult(true, null);

        return new ServiceCallResult(false, response.Error);
    }

    public async Task<ServiceCallResult<OfficerVerificationStatusDto>> GetVerificationStatusAsync(
        int sourceRequestId, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured(out var notConfigured))
            return new ServiceCallResult<OfficerVerificationStatusDto>(false, null, notConfigured);

        var path = _options.StatusPath.Replace("{sourceRequestId}", sourceRequestId.ToString());
        var url = ServiceHttp.BuildUrl(_options.BaseUrl, path);

        var response = await ServiceHttp.SendAsync(
            _http, HttpMethod.Get, url, _options.ApiKey, null, _logger, ServiceName, cancellationToken);

        if (!response.Success)
            return new ServiceCallResult<OfficerVerificationStatusDto>(false, null, response.Error);

        try
        {
            var data = JsonSerializer.Deserialize<OfficerVerificationStatusDto>(response.Body ?? "", ServiceHttp.Json);
            return new ServiceCallResult<OfficerVerificationStatusDto>(data is not null, data,
                data is null ? "The Officer service sent an empty reply." : null);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Could not read the Officer service's verification reply");
            return new ServiceCallResult<OfficerVerificationStatusDto>(false, null,
                "The Officer service sent a reply this service could not read.");
        }
    }

    public async Task<ServiceCallResult<IReadOnlyList<OfficerRecommendationDto>>> GetRecommendationsAsync(
        int farmerId, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured(out var notConfigured))
            return new ServiceCallResult<IReadOnlyList<OfficerRecommendationDto>>(false, null, notConfigured);

        var path = _options.RecommendationsPath.Replace("{farmerId}", farmerId.ToString());
        var url = ServiceHttp.BuildUrl(_options.BaseUrl, path);

        var response = await ServiceHttp.SendAsync(
            _http, HttpMethod.Get, url, _options.ApiKey, null, _logger, ServiceName, cancellationToken);

        if (!response.Success)
            return new ServiceCallResult<IReadOnlyList<OfficerRecommendationDto>>(false, null, response.Error);

        try
        {
            var data = JsonSerializer.Deserialize<List<OfficerRecommendationDto>>(response.Body ?? "[]", ServiceHttp.Json)
                       ?? new List<OfficerRecommendationDto>();
            return new ServiceCallResult<IReadOnlyList<OfficerRecommendationDto>>(true, data, null);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Could not read the Officer service's recommendations reply");
            return new ServiceCallResult<IReadOnlyList<OfficerRecommendationDto>>(false, null,
                "The Officer service sent a reply this service could not read.");
        }
    }

    private bool IsConfigured(out string? error)
    {
        error = string.IsNullOrWhiteSpace(_options.BaseUrl)
            ? "ExternalServices:OfficerService:BaseUrl is not configured."
            : null;
        return error is null;
    }
}
