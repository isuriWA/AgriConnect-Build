using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using AdminService.DTOs;
using AdminService.Entities;
using AdminService.IServices;
using AdminService.Settings;
using Microsoft.Extensions.Options;

namespace AdminService.Services;

public class PlatformClient : IPlatformClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly ExternalServicesOptions _options;
    private readonly ILogger<PlatformClient> _logger;

    public PlatformClient(HttpClient http, IOptions<ExternalServicesOptions> options, ILogger<PlatformClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public Task<RemoteResult<RemoteSummary>> GetSummaryAsync(PlatformService service, CancellationToken ct = default)
        => SendAsync<RemoteSummary>(service, HttpMethod.Get, o => o.SummaryPath, null, ct);

    public Task<RemoteResult<List<RemoteUser>>> GetUsersAsync(PlatformService service, CancellationToken ct = default)
        => SendAsync<List<RemoteUser>>(service, HttpMethod.Get, o => o.UsersPath, null, ct);

    public Task<RemoteResult<List<RemoteTransaction>>> GetTransactionsAsync(
        PlatformService service, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = new List<string>();
        if (from.HasValue) query.Add("from=" + Uri.EscapeDataString(from.Value.ToString("o")));
        if (to.HasValue) query.Add("to=" + Uri.EscapeDataString(to.Value.ToString("o")));
        var suffix = query.Count > 0 ? "?" + string.Join("&", query) : string.Empty;

        return SendAsync<List<RemoteTransaction>>(service, HttpMethod.Get, o => o.TransactionsPath + suffix, null, ct);
    }

    public Task<RemoteResult<List<RemoteFarmerActivity>>> GetFarmerActivitiesAsync(
        int limit, CancellationToken ct = default)
        => SendAsync<List<RemoteFarmerActivity>>(PlatformService.Farmer, HttpMethod.Get,
            o => $"{o.ActivitiesPath}?limit={limit}", null, ct);

    public async Task<RemoteResult<bool>> SetUserStatusAsync(
        PlatformService service, int userId, bool isActive, string? reason, CancellationToken ct = default)
    {
        var body = JsonContent.Create(new { isActive, reason });
        var result = await SendAsync<object>(service, HttpMethod.Put,
            o => o.UserStatusPath.Replace("{id}", userId.ToString()), body, ct);
        return new RemoteResult<bool>(result.Success, result.Success, result.StatusCode, result.Error, result.ElapsedMs);
    }

    private async Task<RemoteResult<T>> SendAsync<T>(
        PlatformService service, HttpMethod method, Func<ExternalServiceOptions, string> path,
        HttpContent? content, CancellationToken ct)
    {
        var options = _options.For(service);
        if (string.IsNullOrWhiteSpace(options.BaseUrl))
            return new RemoteResult<T>(false, default, null, $"ExternalServices:{service}Service:BaseUrl is not configured.", 0);

        var url = options.BaseUrl.TrimEnd('/') + path(options);
        var watch = Stopwatch.StartNew();

        try
        {
            using var request = new HttpRequestMessage(method, url) { Content = content };
            if (!string.IsNullOrWhiteSpace(options.ApiKey))
                request.Headers.Add("X-Api-Key", options.ApiKey);

            using var response = await _http.SendAsync(request, ct);
            watch.Stop();

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                var error = $"{service} service returned {(int)response.StatusCode}: {Trim(body)}";
                _logger.LogWarning("Admin call failed. {Error}", error);
                return new RemoteResult<T>(false, default, (int)response.StatusCode, error, watch.ElapsedMilliseconds);
            }

            if (typeof(T) == typeof(object))
                return new RemoteResult<T>(true, default, (int)response.StatusCode, null, watch.ElapsedMilliseconds);

            var data = await response.Content.ReadFromJsonAsync<T>(Json, ct);
            return new RemoteResult<T>(true, data, (int)response.StatusCode, null, watch.ElapsedMilliseconds);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            watch.Stop();
            _logger.LogWarning(ex, "Admin call to {Service} failed.", service);
            return new RemoteResult<T>(false, default, null, Trim($"Could not reach the {service} service: {ex.Message}"), watch.ElapsedMilliseconds);
        }
    }

    private static string Trim(string s) => s.Length <= 450 ? s : s[..450];
}
