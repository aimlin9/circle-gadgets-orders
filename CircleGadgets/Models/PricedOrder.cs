namespace CircleGadgets.Models;

// An order after checkout: its subtotal, every adjustment made and the final total.
public sealed record PricedOrder(
    Order Order,
    decimal Subtotal,
    IReadOnlyList<Adjustment> Adjustments,
    decimal Total);
