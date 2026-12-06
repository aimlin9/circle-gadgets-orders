namespace CircleGadgets.Models;

// One change to an order's total: negative for a discount, positive for a fee.
public sealed record Adjustment(string Rule, decimal Amount);
