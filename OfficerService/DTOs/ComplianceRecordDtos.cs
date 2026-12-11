using System.ComponentModel.DataAnnotations;
using OfficerService.Entities;

namespace OfficerService.DTOs;

public class CreateComplianceRecordDto
{
    public ComplianceSubjectType SubjectType { get; set; }

    [Range(1, int.MaxValue)]
    public int SubjectId { get; set; }

    [Required, StringLength(150)]
    public string SubjectName { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Standard { get; set; } = string.Empty;

    public ComplianceStatus Status { get; set; } = ComplianceStatus.Compliant;

    [Required, StringLength(2000)]
    public string Findings { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? CorrectiveAction { get; set; }

    public DateTime? InspectedAt { get; set; }

    public DateTime? NextReviewDate { get; set; }
}

///Re-inspection of an existing record
public class UpdateComplianceRecordDto
{
    public ComplianceStatus Status { get; set; }

    [Required, StringLength(2000)]
    public string Findings { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? CorrectiveAction { get; set; }

    public DateTime? NextReviewDate { get; set; }
}

public record ComplianceRecordResponseDto(
    int Id,
    int OfficerId,
    string OfficerName,
    ComplianceSubjectType SubjectType,
    int SubjectId,
    string SubjectName,
    string Standard,
    ComplianceStatus Status,
    string Findings,
    string? CorrectiveAction,
    DateTime InspectedAt,
    DateTime? NextReviewDate,
    bool IsReviewDue);
