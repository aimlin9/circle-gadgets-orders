namespace CircleGadgets.Models;

// One product line on an order: what was bought, how many and the unit price in GHS.
public sealed record OrderLine(string Product, int Qty, decimal Price)
{
    // Line total is quantity times unit price.
    public decimal LineTotal => Qty * Price;
}
