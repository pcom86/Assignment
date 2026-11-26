namespace PremiumLoyalty.Domain;

/// <summary>
/// Result of a premium calculation, carrying the full breakdown so the
/// reason for a billed amount can be audited.
/// </summary>
public sealed record PremiumQuote(
    decimal BaseMonthlyPremium,
    decimal DiscountRate,
    decimal DiscountAmount,
    decimal FinalMonthlyPremium,
    bool LoyaltyDiscountApplied);
