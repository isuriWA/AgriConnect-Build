namespace OfficerService.DTOs;
public record VerificationDecisionCallback(
    int SourceRequestId,
    string ReferenceNumber,
    string Decision,                 
    string? Remarks,
    DateTime DecidedAt,
    int OfficerId,
    string OfficerName,
    IReadOnlyList<ApprovedQuotationCallback> ApprovedQuotations);

///Details of quotations that are approved
public record ApprovedQuotationCallback(
    int SourceQuotationId,
    int SupplierId,
    string SupplierName,
    decimal UnitPrice,
    decimal TotalPrice,
    decimal StockQuantity,
    DateTime EstimatedDeliveryDate,
    string Suitability,              
    string? SuitabilityNotes);
