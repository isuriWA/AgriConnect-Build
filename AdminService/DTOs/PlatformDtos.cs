using AdminService.Entities;

namespace AdminService.DTOs;

public class RemoteUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Region { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class RemoteTransaction
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string? Party { get; set; }
    public string? Region { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public record RemoteFarmerActivity(
    int Id, string Type, string Reference, string FarmerName, string Region,
    string Status, DateTime CreatedAt);

public class RemoteSummary
{
    public Dictionary<string, decimal> Metrics { get; set; } = new();
}

public record RemoteResult<T>(bool Success, T? Data, int? StatusCode, string? Error, long ElapsedMs);

// ---- What Admin returns to its own clients ----

public record PlatformUserDto(
    PlatformService Service, int Id, string Name, string Email, string? Phone, string? Region,
    bool IsActive, DateTime? CreatedAt, DateTime? LastLoginAt);

public record PlatformTransactionDto(
    PlatformService Service, string Type, int Id, string Reference, string? Party, string? Region,
    string Status, decimal? Amount, DateTime CreatedAt);

/// <summary>Whether one service answered, so a down service shows up instead of silently emptying a list.</summary>
public record ServiceFetchStatusDto(PlatformService Service, bool Reachable, string? Error);

public record UserListResponseDto(
    IReadOnlyList<PlatformUserDto> Users, int Total, IReadOnlyList<ServiceFetchStatusDto> Services);

public record UserStatusResultDto(PlatformService Service, int UserId, bool IsActive);

public record ServiceUserCountDto(PlatformService Service, bool Reachable, int Total, int Active, int Inactive);
