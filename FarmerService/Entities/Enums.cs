namespace FarmerService.Entities;

public enum SupplyRequestStatus
{
    Submitted,          // saved, not yet accepted by the Officer service
    UnderVerification,  // forwarded to the officer; suppliers are quoting
    Approved,           // officer approved; the farmer compares quotations and confirms an order
    Rejected,           // officer rejected (see VerificationRemarks)
    OrderConfirmed,     // the farmer picked a supplier
    Cancelled
}

/// <summary>Whether a message to another service was delivered. Used for the Officer and Supplier calls.</summary>
public enum SyncStatus
{
    NotSent,
    Sent,
    Failed
}

public enum OrderStatus
{
    Confirmed,   // farmer confirmed, supplier notified
    InTransit,   // supplier is delivering
    Delivered,
    Cancelled
}

public enum ListingStatus
{
    Active,
    Sold,
    Withdrawn
}

public enum InquirerType
{
    Buyer,
    Supplier
}

public enum InquiryStatus
{
    New,
    Read,
    Replied
}
