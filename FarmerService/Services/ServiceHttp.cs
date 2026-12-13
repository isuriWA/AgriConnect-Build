using System.Net.Http.Json;
using System.Text.Json;

namespace FarmerService.Services;

/// <summary>What came back from a call to another service.</summary>
internal record ServiceHttpResponse(bool Success, int StatusCode, string? Body, string? Error);

/// <summary>
/// One place that sends JSON to another AgriConnect service with the X-Api-Key header.
/// Used by the Officer and Supplier clients so the error handling is written only once.
/// </summary>
internal static class ServiceHttp
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string BuildUrl(string baseUrl, string path) =>
        baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');

    public static async Task<ServiceHttpResponse> SendAsync(
        HttpClient http, HttpMethod method, string url, string? apiKey, object? body,
        ILogger logger, string serviceName, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);

            if (body is not null)
                request.Content = JsonContent.Create(body, body.GetType(), null, Json);

            if (!string.IsNullOrWhiteSpace(apiKey))
                request.Headers.Add("X-Api-Key", apiKey);

            using var response = await http.SendAsync(request, cancellationToken);
            var text = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode)
                return new ServiceHttpResponse(true, (int)response.StatusCode, text, null);

            var shortBody = text.Length > 200 ? text[..200] : text;
            logger.LogWarning("{Service} returned {Status} for {Method} {Url}: {Body}",
                serviceName, (int)response.StatusCode, method, url, shortBody);

            return new ServiceHttpResponse(false, (int)response.StatusCode, text,
                $"{serviceName} returned {(int)response.StatusCode}: {shortBody}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Could not reach the {Service} at {Url}", serviceName, url);
            return new ServiceHttpResponse(false, 0, null, $"Could not reach the {serviceName}: {ex.Message}");
        }
    }
}
