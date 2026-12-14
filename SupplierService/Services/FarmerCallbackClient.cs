using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using SupplierService.DTOs;
using SupplierService.IServices;
using SupplierService.Settings;

namespace SupplierService.Services;

public class FarmerCallbackClient : IFarmerCallbackClient
{
    private readonly HttpClient _http;
    private readonly FarmerServiceOptions _options;
    private readonly ILogger<FarmerCallbackClient> _logger;

    public FarmerCallbackClient(HttpClient http, IOptions<FarmerServiceOptions> options, ILogger<FarmerCallbackClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CallbackResult> SendDeliveryStatusAsync(int sourceOrderId, FarmerDeliveryStatusPayload payload, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
            return new CallbackResult(false, null, "ExternalServices:FarmerService:BaseUrl is not configured.");

        // FarmerService only accepts InTransit (1) and Delivered (2) here. Processing keeps the farmer's
        // order at Confirmed, and a supplier-side cancellation has no matching Farmer endpoint, so neither is sent.
        int? farmerStatus = payload.Status switch
        {
            "Dispatched" => 1,
            "Delivered" => 2,
            _ => null
        };
        if (farmerStatus is null)
            return new CallbackResult(true, null, null);

        var url = _options.BaseUrl.TrimEnd('/') + _options.DeliveryStatusPath.Replace("{sourceOrderId}", sourceOrderId.ToString());

        try
        {
            var requestBody = new
            {
                status = farmerStatus,
                notes = payload.Note,
                deliveredAt = farmerStatus == 2 ? payload.UpdatedAt : (DateTime?)null
            };
            using var request = new HttpRequestMessage(HttpMethod.Patch, url) { Content = JsonContent.Create(requestBody) };
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
                request.Headers.Add("X-Api-Key", _options.ApiKey);

            using var response = await _http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return new CallbackResult(true, (int)response.StatusCode, null);

            var body = await response.Content.ReadAsStringAsync(ct);
            var error = $"FarmerService returned {(int)response.StatusCode}: {Trim(body)}";
            _logger.LogWarning("Delivery status push failed. {Error}", error);
            return new CallbackResult(false, (int)response.StatusCode, error);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Delivery status push could not reach FarmerService.");
            return new CallbackResult(false, null, Trim($"Could not reach FarmerService: {ex.Message}"));
        }
    }

    private static string Trim(string s) => s.Length <= 450 ? s : s[..450];
}
