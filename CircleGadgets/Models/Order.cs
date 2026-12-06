namespace CircleGadgets.Models;

// A valid customer order, built only after it has passed every check.
public sealed record Order(
    string Id,
    string Customer,
    string CustomerType,
    string Area,
    DateOnly Date,
    IReadOnlyList<OrderLine> Lines)
{
    // Subtotal is the sum of all line totals, before any discount or delivery fee.
    public decimal Subtotal => Lines.Sum(line => line.LineTotal);
}
