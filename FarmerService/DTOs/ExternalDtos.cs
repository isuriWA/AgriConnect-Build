namespace FarmerService.DTOs;

// ---------------------------------------------------------------------------------
// Messages this service SENDS to the Officer and Supplier services, and the parts of
// their replies it reads. Names are serialised in camelCase.
// ---------------------------------------------------------------------------------

/// <summary>Sent to the Officer service: POST /api/verifications.</summary>
public record ForwardRequestPayload(
    int SourceRequestId,
    int FarmerId,
    string FarmerName,
    string Region,
    string ItemName,
    decimal Quantity,
    string DeliveryLocation,
    DateTime PreferredDate);

/// <summary>Sent to the Supplier service so suppliers in the region can quote.</summary>
public record SupplierNewRequestPayload(
    int SourceRequestId,
    string ReferenceNumber,
    int FarmerId,
    string FarmerName,
    string Region,
    string ItemName,
    decimal Quantity,
    string DeliveryLocation,
    DateTime PreferredDate,
    string? Notes);

/// <summary>Sent to the Supplier service when the farmer confirms an order.</summary>
public record SupplierOrderPayload(
    int OrderId,
    string OrderNumber,
    int SourceRequestId,
    int SourceQuotationId,
    int SupplierId,
    int FarmerId,
    string FarmerName,
    string FarmerPhone,
    string ItemName,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string DeliveryLocation,
    DateTime ExpectedDeliveryDate,
    string? DeliveryInstructions,
    DateTime ConfirmedAt);

/// <summary>Sent to the Supplier service when the farmer cancels a confirmed order.</summary>
public record SupplierOrderCancelledPayload(
    int OrderId,
    string OrderNumber,
    int SourceRequestId,
    int SupplierId,
    DateTime CancelledAt);

/// <summary>The parts of the Officer's verification record the farmer needs (read from GET /api/verifications/by-request/{id}).</summary>
public record OfficerVerificationStatusDto(
    string ReferenceNumber,
    string Status,
    string? AssignedOfficerName,
    string? DecisionRemarks,
    DateTime SubmittedAt,
    DateTime DueDate,
    bool IsOverdue,
    DateTime? DecidedAt,
    string CallbackStatus);

/// <summary>An officer's recommendation (read from GET /api/recommendations/for-farmer/{id}).</summary>
public record OfficerRecommendationDto(
    int Id,
    int OfficerId,
    string OfficerName,
    int? VerificationRequestId,
    int? TargetFarmerId,
    int? TargetSupplierId,
    string Title,
    string Details,
    string Priority,
    DateTime CreatedAt);
