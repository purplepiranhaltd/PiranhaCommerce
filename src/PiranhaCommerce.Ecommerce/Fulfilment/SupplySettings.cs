namespace PiranhaCommerce.Ecommerce;

/// <summary>The shop's choices about supplying orders. At most one row.</summary>
public class SupplySettings
{
    public int Id { get; set; }
    public required string Rule { get; set; }

    /// <summary>Staff who fulfil orders at a location may answer buyers' return requests for the items that location supplies. Off: only whole-business staff.</summary>
    public bool LocationsAnswerReturnRequests { get; set; }
}
