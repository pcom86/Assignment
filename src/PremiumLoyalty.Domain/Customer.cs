namespace PremiumLoyalty.Domain;

/// <summary>
/// A policyholder, modelled with only the fields the loyalty discount needs.
/// </summary>
public sealed record Customer
{
    public required string Id { get; init; }

    /// <summary>Date the customer's relationship with us began. Tenure is measured from here.</summary>
    public required DateOnly CustomerSince { get; init; }

    /// <summary>Whether the customer currently holds an active policy.</summary>
    public required bool IsActive { get; init; }
}
