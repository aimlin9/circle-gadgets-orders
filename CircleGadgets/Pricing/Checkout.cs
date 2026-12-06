using CircleGadgets.Models;

namespace CircleGadgets.Pricing;

// Runs the price rules, in order, over each order and records every adjustment.
public sealed class Checkout(IReadOnlyList<IPriceRule> rules)
{
    // The shop's standard rules, in the order they must run.
    public static Checkout CreateDefault() =>
        new([new StudentDiscount(), new LoyaltyDiscount(), new DeliveryCharge()]);

    // Prices one order, given which order number this is for the customer.
    public PricedOrder Price(Order order, int customerOrderNumber)
    {
        decimal subtotal = order.Subtotal;
        decimal running = subtotal;
        var adjustments = new List<Adjustment>();

        foreach (var rule in rules)
        {
            var adjustment = rule.Apply(new PriceContext(order, customerOrderNumber, subtotal, running));
            if (adjustment is null)
                continue;

            adjustments.Add(adjustment);
            running += adjustment.Amount;
        }

        return new PricedOrder(order, subtotal, adjustments, running);
    }

    // Prices all orders in date order (then by id), counting each customer's orders as it goes.
    public IReadOnlyList<PricedOrder> PriceAll(IEnumerable<Order> orders)
    {
        var orderCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var priced = new List<PricedOrder>();

        foreach (var order in orders.OrderBy(o => o.Date).ThenBy(o => o.Id, StringComparer.Ordinal))
        {
            int number = orderCounts.GetValueOrDefault(order.Customer) + 1;
            orderCounts[order.Customer] = number;
            priced.Add(Price(order, number));
        }

        return priced;
    }
}
