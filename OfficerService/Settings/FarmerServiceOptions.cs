namespace OfficerService.Settings;

public class FarmerServiceOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string DecisionPath { get; set; } = string.Empty;
    public string ActivitiesPath { get; set; } = "/api/admin/activities";
    public string ApiKey { get; set; } = string.Empty;
}
