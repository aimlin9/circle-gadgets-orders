using CircleGadgets.Models;
using CircleGadgets.Pricing;

namespace CircleGadgets.Tests;

public class PricingTests
{
    // Runs a single rule against an order with a given order number and running total.
    private static Adjustment? ApplyRule(IPriceRule rule, Order order, int orderNumber = 1, decimal? running = null) =>
        rule.Apply(new PriceContext(order, orderNumber, order.Subtotal, running ?? order.Subtotal));

    [Theory]
    [InlineData("Student", 100.00, -8.00)]
    [InlineData("Student", 165.00, -13.20)]
    [InlineData("Regular", 100.00, null)]
    public void StudentDiscount_TakesEightPercentOffOnlyForStudents(string type, double subtotal, double? expected)
    {
        var adjustment = ApplyRule(new StudentDiscount(), TestData.Order(type: type, value: (decimal)subtotal));

        Assert.Equal(expected is null ? null : (decimal)expected.Value, adjustment?.Amount);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void LoyaltyDiscount_AppliesFromThirdOrderOnwards(int orderNumber, bool applies)
    {
        var adjustment = ApplyRule(new LoyaltyDiscount(), TestData.Order(value: 200m), orderNumber);

        Assert.Equal(applies ? -15m : null, adjustment?.Amount);
    }

    [Fact]
    public void LoyaltyDiscount_NeverTakesTotalBelowZero()
    {
        var adjustment = ApplyRule(new LoyaltyDiscount(), TestData.Order(value: 10m), orderNumber: 3);

        Assert.Equal(-10m, adjustment!.Amount);
    }

    [Theory]
    [InlineData("Pickup", 0)]
    [InlineData("Circle", 10)]
    [InlineData("Osu", 15)]
    [InlineData("Madina", 25)]
    [InlineData("Kasoa", 35)]
    public void DeliveryCharge_UsesTheAreaFee(string area, int fee)
    {
        var adjustment = ApplyRule(new DeliveryCharge(), TestData.Order(area: area, value: 200m));

        Assert.Equal((decimal)fee, adjustment!.Amount);
    }

    [Theory]
    [InlineData(999.99, 35)]
    [InlineData(1000.00, 35)]
    [InlineData(1000.01, 0)]
    [InlineData(2500.00, 0)]
    public void DeliveryCharge_IsFreeOnlyOverOneThousand(double total, int expectedFee)
    {
        var adjustment = ApplyRule(new DeliveryCharge(), TestData.Order(area: "Kasoa", value: (decimal)total));

        Assert.Equal((decimal)expectedFee, adjustment!.Amount);
    }

    [Fact]
    public void Checkout_RunsRulesInOrderAndRecordsEachAdjustment()
    {
        // Student, 3rd order, Madina: 470 - 37.60 - 15 + 25 = 442.40
        var order = new Order("CG-9", "Adjoa Ansah", "Student", "Madina", new DateOnly(2026, 12, 4),
            [new OrderLine("Oraimo 20000mAh power bank", 1, 350m), new OrderLine("Type-C fast charger", 1, 120m)]);

        var priced = Checkout.CreateDefault().Price(order, customerOrderNumber: 3);

        Assert.Equal(470m, priced.Subtotal);
        Assert.Equal([-37.60m, -15m, 25m], priced.Adjustments.Select(a => a.Amount));
        Assert.StartsWith("Student", priced.Adjustments[0].Rule);
        Assert.StartsWith("Loyalty", priced.Adjustments[1].Rule);
        Assert.StartsWith("Delivery", priced.Adjustments[2].Rule);
        Assert.Equal(442.40m, priced.Total);
    }

    [Fact]
    public void Checkout_CountsOrdersByDateThenIdAndUsesDiscountedTotalForFreeDelivery()
    {
        // Given out of date order; the 2026-12-03 order is the customer's 3rd.
        // A student with a 1,050 subtotal drops to 966 after 8%, so still pays delivery.
        var orders = new[]
        {
            TestData.Order(id: "CG-3", date: "2026-12-03", type: "Student", area: "Osu", value: 1050m),
            TestData.Order(id: "CG-2", date: "2026-12-01", value: 100m),
            TestData.Order(id: "CG-1", date: "2026-12-01", value: 100m),
        };

        var priced = Checkout.CreateDefault().PriceAll(orders);

        Assert.Equal(["CG-1", "CG-2", "CG-3"], priced.Select(p => p.Order.Id));
        Assert.DoesNotContain(priced[1].Adjustments, a => a.Rule.StartsWith("Loyalty"));
        Assert.Contains(priced[2].Adjustments, a => a.Rule.StartsWith("Loyalty") && a.Amount == -15m);
        Assert.Equal(1050m - 84m - 15m + 15m, priced[2].Total);
    }
}
