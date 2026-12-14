using FarmerService.DTOs;
using FarmerService.IServices;
using FarmerService.Settings;
using Microsoft.Extensions.Options;

namespace FarmerService.Services;

/// <summary>Calls the Supplier service. A failure never throws: the result says whether it worked.</summary>
public class SupplierServiceClient : ISupplierServiceClient
{
    private const string ServiceName = "Supplier service";

    private readonly HttpClient _http;
    private readonly SupplierServiceOptions _options;
    private readonly ILogger<SupplierServiceClient> _logger;

    public SupplierServiceClient(
        HttpClient http, IOptions<SupplierServiceOptions> options, ILogger<SupplierServiceClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public Task<ServiceCallResult> NotifyNewRequestAsync(
        SupplierNewRequestPayload payload, CancellationToken cancellationToken = default) =>
        PostAsync(_options.NewRequestPath, payload, cancellationToken);

    public Task<ServiceCallResult> NotifyOrderConfirmedAsync(
        SupplierOrderPayload payload, CancellationToken cancellationToken = default) =>
        PostAsync(_options.OrderConfirmedPath, payload, cancellationToken);

    public Task<ServiceCallResult> NotifyOrderCancelledAsync(
        SupplierOrderCancelledPayload payload, CancellationToken cancellationToken = default) =>
        PostAsync(_options.OrderCancelledPath.Replace("{orderId}", payload.OrderId.ToString()), payload, cancellationToken);

    private async Task<ServiceCallResult> PostAsync(string path, object payload, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
            return new ServiceCallResult(false, "ExternalServices:SupplierService:BaseUrl is not configured.");

        var url = ServiceHttp.BuildUrl(_options.BaseUrl, path);
        var response = await ServiceHttp.SendAsync(
            _http, HttpMethod.Post, url, _options.ApiKey, payload, _logger, ServiceName, cancellationToken);

        return new ServiceCallResult(response.Success, response.Error);
    }
}
