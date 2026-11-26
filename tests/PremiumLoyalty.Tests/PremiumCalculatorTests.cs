using System.Globalization;
using PremiumLoyalty.Domain;

namespace PremiumLoyalty.Tests;

public class PremiumCalculatorTests
{
    private static DateOnly Date(string iso) =>
        DateOnly.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static decimal Money(string value) =>
        decimal.Parse(value, CultureInfo.InvariantCulture);

    private static Customer Customer(string since, bool isActive = true) => new()
    {
        Id = "C-1",
        CustomerSince = Date(since),
        IsActive = isActive
    };

    [Theory]
    [InlineData("2026-11-25", false)]
    [InlineData("2026-11-26", true)]
    [InlineData("2026-11-27", true)]
    public void Eligibility_StartsOnTheTwoYearAnniversary(string asOf, bool expected)
    {
        var customer = Customer("2024-11-26");

        Assert.Equal(expected, PremiumCalculator.IsEligibleForLoyaltyDiscount(customer, Date(asOf)));
    }

    [Theory]
    [InlineData("2026-02-27", false)]
    [InlineData("2026-02-28", true)]
    public void LeapDayStart_HasItsAnniversaryOn28February(string asOf, bool expected)
    {
        var customer = Customer("2024-02-29");

        Assert.Equal(expected, PremiumCalculator.IsEligibleForLoyaltyDiscount(customer, Date(asOf)));
    }

    [Theory]
    [InlineData("2028-02-29", false)]
    [InlineData("2028-03-01", true)]
    public void TwoYearsSpanningALeapDay_StillEndsOnTheCalendarAnniversary(string asOf, bool expected)
    {
        var customer = Customer("2026-03-01");

        Assert.Equal(expected, PremiumCalculator.IsEligibleForLoyaltyDiscount(customer, Date(asOf)));
    }

    [Theory]
    [InlineData("2026-11-26", false)]
    [InlineData("2025-11-26", false)]
    [InlineData("2000-01-01", true)]
    public void TenureExtremes(string since, bool expected)
    {
        Assert.Equal(expected, PremiumCalculator.IsEligibleForLoyaltyDiscount(Customer(since), Date("2026-11-26")));
    }

    [Fact]
    public void InactiveCustomer_WithLongTenure_PaysFullPremium()
    {
        var quote = PremiumCalculator.CalculateMonthlyPremium(
            Customer("2015-01-01", isActive: false), 100m, Date("2026-11-26"));

        Assert.False(quote.LoyaltyDiscountApplied);
        Assert.Equal(0m, quote.DiscountRate);
        Assert.Equal(0m, quote.DiscountAmount);
        Assert.Equal(100m, quote.FinalMonthlyPremium);
    }

    [Fact]
    public void IneligibleCustomer_PaysFullPremium()
    {
        var quote = PremiumCalculator.CalculateMonthlyPremium(Customer("2026-01-01"), 250.75m, Date("2026-11-26"));

        Assert.False(quote.LoyaltyDiscountApplied);
        Assert.Equal(0m, quote.DiscountAmount);
        Assert.Equal(250.75m, quote.FinalMonthlyPremium);
    }

    [Theory]
    [InlineData("100", "15.00", "85.00")]
    [InlineData("99.99", "15.00", "84.99")]
    [InlineData("0.30", "0.04", "0.26")]
    [InlineData("0.50", "0.08", "0.42")]
    [InlineData("0.01", "0.00", "0.01")]
    [InlineData("0", "0", "0")]
    public void EligibleCustomer_GetsFifteenPercentOff_RoundedHalfToEven(
        string basePremium, string expectedDiscount, string expectedFinal)
    {
        var quote = PremiumCalculator.CalculateMonthlyPremium(
            Customer("2020-01-01"), Money(basePremium), Date("2026-11-26"));

        Assert.True(quote.LoyaltyDiscountApplied);
        Assert.Equal(0.15m, quote.DiscountRate);
        Assert.Equal(Money(expectedDiscount), quote.DiscountAmount);
        Assert.Equal(Money(expectedFinal), quote.FinalMonthlyPremium);
        Assert.Equal(quote.BaseMonthlyPremium, quote.DiscountAmount + quote.FinalMonthlyPremium);
    }

    [Fact]
    public void NegativePremium_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PremiumCalculator.CalculateMonthlyPremium(Customer("2020-01-01"), -0.01m, Date("2026-11-26")));
    }

    [Fact]
    public void PremiumWithFractionsOfACent_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            PremiumCalculator.CalculateMonthlyPremium(Customer("2020-01-01"), 10.005m, Date("2026-11-26")));
    }

    [Fact]
    public void CustomerSinceAfterAsOfDate_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            PremiumCalculator.CalculateMonthlyPremium(Customer("2026-11-27"), 100m, Date("2026-11-26")));
    }

    [Fact]
    public void FutureDatedInactiveCustomer_StillThrows()
    {
        Assert.Throws<ArgumentException>(() =>
            PremiumCalculator.IsEligibleForLoyaltyDiscount(Customer("2026-11-27", isActive: false), Date("2026-11-26")));
    }

    [Fact]
    public void NullCustomer_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            PremiumCalculator.CalculateMonthlyPremium(null!, 100m, Date("2026-11-26")));
    }
}
