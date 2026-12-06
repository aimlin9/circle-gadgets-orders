using CircleGadgets.Models;

namespace CircleGadgets.Pricing;

// From a customer's 3rd valid order onwards, take GHS 15 off (never below zero).
public sealed class LoyaltyDiscount : IPriceRule
{
    public const int FromOrderNumber = 3;
    public const decimal Amount = 15m;

    public Adjustment? Apply(PriceContext context)
    {
        if (context.CustomerOrderNumber < FromOrderNumber)
            return null;

        // Only take off as much as is left, so the total cannot go negative.
        decimal discount = Math.Min(Amount, Math.Max(context.RunningTotal, 0m));
        return new Adjustment($"Loyalty discount (order #{context.CustomerOrderNumber})", -discount);
    }
}
