namespace FarmerService.Entities;

/// <summary>A supplier quotation the officer found suitable, received with the officer's decision.</summary>
public class ApprovedQuotation
{
    public int Id { get; set; }

    public int SupplyRequestId { get; set; }
    public SupplyRequest? SupplyRequest { get; set; }

    /// <summary>Id of the quotation in the Supplier service.</summary>
    public int SourceQuotationId { get; set; }

    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal StockQuantity { get; set; }
    public DateTime EstimatedDeliveryDate { get; set; }

    /// <summary>"Suitable" or "ConditionallySuitable", as rated by the officer.</summary>
    public string Suitability { get; set; } = string.Empty;
    public string? SuitabilityNotes { get; set; }

    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;

    /// <summary>True for the quotation the farmer chose when confirming the order.</summary>
    public bool IsSelected { get; set; }
}
