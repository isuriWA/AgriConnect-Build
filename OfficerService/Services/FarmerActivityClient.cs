using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using OfficerService.DTOs;
using OfficerService.IServices;
using OfficerService.Settings;

namespace OfficerService.Services;

public class FarmerActivityClient : IFarmerActivityClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly FarmerServiceOptions _options;
    private readonly ILogger<FarmerActivityClient> _logger;

    public FarmerActivityClient(
        HttpClient http, IOptions<FarmerServiceOptions> options, ILogger<FarmerActivityClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FarmerActivityDto>> GetRecentAsync(
        int limit, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
            return [];

        var url = $"{_options.BaseUrl.TrimEnd('/')}{_options.ActivitiesPath}?limit={limit}";
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
                request.Headers.Add("X-Api-Key", _options.ApiKey);

            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "FarmerService returned {Status} while fetching recent activities.",
                    (int)response.StatusCode);
                return [];
            }

            return await response.Content.ReadFromJsonAsync<List<FarmerActivityDto>>(Json, ct) ?? [];
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Could not fetch recent farmer activities.");
            return [];
        }
    }
}
