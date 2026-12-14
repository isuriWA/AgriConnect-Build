using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using SupplierService.DTOs;
using SupplierService.IServices;
using SupplierService.Settings;

namespace SupplierService.Services;

public class OfficerCallbackClient : IOfficerCallbackClient
{
    private readonly HttpClient _http;
    private readonly OfficerServiceOptions _options;
    private readonly ILogger<OfficerCallbackClient> _logger;

    public OfficerCallbackClient(HttpClient http, IOptions<OfficerServiceOptions> options, ILogger<OfficerCallbackClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CallbackResult> SendQuotationAsync(int sourceRequestId, OfficerQuotationPayload payload, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
            return new CallbackResult(false, null, "ExternalServices:OfficerService:BaseUrl is not configured.");

        var url = _options.BaseUrl.TrimEnd('/') + _options.QuotationPath.Replace("{sourceRequestId}", sourceRequestId.ToString());

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
                request.Headers.Add("X-Api-Key", _options.ApiKey);

            using var response = await _http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return new CallbackResult(true, (int)response.StatusCode, null);

            var body = await response.Content.ReadAsStringAsync(ct);
            // Officer says 409 "Quotation N has already been forwarded." -> the quote is already there, treat as success.
            if ((int)response.StatusCode == 409 && body.Contains("already been forwarded", StringComparison.OrdinalIgnoreCase))
                return new CallbackResult(true, 409, null);

            var error = $"OfficerService returned {(int)response.StatusCode}: {Trim(body)}";
            _logger.LogWarning("Quotation push failed. {Error}", error);
            return new CallbackResult(false, (int)response.StatusCode, error);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Quotation push could not reach OfficerService.");
            return new CallbackResult(false, null, Trim($"Could not reach OfficerService: {ex.Message}"));
        }
    }

    private static string Trim(string s) => s.Length <= 450 ? s : s[..450];
}
