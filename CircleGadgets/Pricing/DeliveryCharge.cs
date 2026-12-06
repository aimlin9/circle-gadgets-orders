using CircleGadgets.Models;

namespace CircleGadgets.Pricing;

// Adds the delivery fee for the area, free when the total after discounts is over GHS 1,000.
public sealed class DeliveryCharge : IPriceRule
{
    public const decimal FreeDeliveryOver = 1000m;

    // Delivery fee in GHS for each allowed area.
    public static readonly IReadOnlyDictionary<string, decimal> Fees = new Dictionary<string, decimal>
    {
        ["Pickup"] = 0m,
        ["Circle"] = 10m,
        ["Osu"] = 15m,
        ["Madina"] = 25m,
        ["Kasoa"] = 35m,
    };

    public Adjustment? Apply(PriceContext context)
    {
        string area = context.Order.Area;

        // Big orders get free delivery; record it so the report shows why there is no fee.
        if (context.RunningTotal > FreeDeliveryOver)
            return new Adjustment($"Delivery ({area}) - free over GHS 1,000", 0m);

        return new Adjustment($"Delivery ({area})", Fees[area]);
    }
}
