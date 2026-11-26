namespace PremiumLoyalty.Domain;

/// <summary>
/// Monthly premium calculation with the long-standing-customer discount.
/// The interpretation decisions behind each rule are recorded in SUBMISSION.md.
/// </summary>
public static class PremiumCalculator
{
    public const decimal LoyaltyDiscountRate = 0.15m;
    public const int LoyaltyYearsThreshold = 2;

    /// <summary>
    /// True when an active customer has reached their
    /// <see cref="LoyaltyYearsThreshold"/>-year calendar anniversary on or before
    /// <paramref name="asOf"/>. A 29 February start has its anniversary on 28 February.
    /// </summary>
    /// <exception cref="ArgumentException"><c>CustomerSince</c> is after <paramref name="asOf"/>.</exception>
    public static bool IsEligibleForLoyaltyDiscount(Customer customer, DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(customer);

        if (customer.CustomerSince > asOf)
            throw new ArgumentException(
                $"CustomerSince ({customer.CustomerSince:O}) is after the as-of date ({asOf:O}).",
                nameof(customer));

        return customer.IsActive
            && customer.CustomerSince.AddYears(LoyaltyYearsThreshold) <= asOf;
    }

    /// <summary>
    /// Prices one month for <paramref name="customer"/> as at <paramref name="asOf"/>.
    /// The discount is taken off the base premium and rounded to cents with
    /// banker's rounding; the final premium is the base less that rounded discount.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="baseMonthlyPremium"/> is negative.</exception>
    /// <exception cref="ArgumentException"><paramref name="baseMonthlyPremium"/> has fractions of a cent.</exception>
    public static PremiumQuote CalculateMonthlyPremium(
        Customer customer,
        decimal baseMonthlyPremium,
        DateOnly asOf)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentOutOfRangeException.ThrowIfNegative(baseMonthlyPremium);
        if (decimal.Round(baseMonthlyPremium, 2) != baseMonthlyPremium)
            throw new ArgumentException(
                "Premium must be a whole number of cents.", nameof(baseMonthlyPremium));

        var eligible = IsEligibleForLoyaltyDiscount(customer, asOf);
        var rate = eligible ? LoyaltyDiscountRate : 0m;
        var discount = Math.Round(baseMonthlyPremium * rate, 2, MidpointRounding.ToEven);

        return new PremiumQuote(
            BaseMonthlyPremium: baseMonthlyPremium,
            DiscountRate: rate,
            DiscountAmount: discount,
            FinalMonthlyPremium: baseMonthlyPremium - discount,
            LoyaltyDiscountApplied: eligible);
    }
}
