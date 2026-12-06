using CircleGadgets.Models;

namespace CircleGadgets.Pricing;

// Students get 8% off the subtotal.
public sealed class StudentDiscount : IPriceRule
{
    public const decimal Rate = 0.08m;

    public Adjustment? Apply(PriceContext context)
    {
        if (context.Order.CustomerType != "Student")
            return null;

        return new Adjustment("Student discount (8%)", -(context.Subtotal * Rate));
    }
}
