using CircleGadgets.Models;

namespace CircleGadgets.Pricing;

// What a price rule can see: the order, which order this is for the customer, and the running total so far.
public sealed record PriceContext(Order Order, int CustomerOrderNumber, decimal Subtotal, decimal RunningTotal);
