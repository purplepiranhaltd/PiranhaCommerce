namespace PiranhaCommerce.Ecommerce;

/// <summary>Where a buyer's request to send goods back stands.</summary>
public enum ReturnRequestStatus
{
    /// <summary>Asked for, waiting for staff.</summary>
    Requested,
    /// <summary>Staff said yes. The goods have not been recorded as received yet.</summary>
    Approved,
    Rejected,
    /// <summary>The buyer withdrew it before staff answered.</summary>
    Cancelled,
    /// <summary>The goods arrived and staff recorded the return against this request.</summary>
    Received,
}
