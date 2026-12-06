using CircleGadgets.Models;

namespace CircleGadgets.Pricing;

// A single pricing rule. Returns the adjustment it makes, or null if it does not apply.
public interface IPriceRule
{
    Adjustment? Apply(PriceContext context);
}
