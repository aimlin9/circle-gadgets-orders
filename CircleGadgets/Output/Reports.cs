using CircleGadgets.Models;

namespace CircleGadgets.Output;

// Builds every report from the priced and rejected orders using LINQ.
public sealed class Reports(IReadOnlyList<PricedOrder> accepted, IReadOnlyList<RejectedOrder> rejected)
{
    public IReadOnlyList<PricedOrder> Accepted => accepted;
    public IReadOnlyList<RejectedOrder> Rejected => rejected;

    // Counts, total revenue and average order value (0 when nothing was accepted).
    public OverviewRow Overview()
    {
        decimal revenue = accepted.Sum(o => o.Total);
        decimal average = accepted.Count == 0 ? 0m : revenue / accepted.Count;
        return new OverviewRow(accepted.Count + rejected.Count, accepted.Count, rejected.Count, revenue, average);
    }

    // Biggest spenders first; ties broken by name.
    public IReadOnlyList<CustomerRow> TopCustomers(int count = 3) =>
        accepted
            .GroupBy(o => o.Order.Customer, StringComparer.OrdinalIgnoreCase)
            .Select(g => new CustomerRow(g.First().Order.Customer, g.Count(), g.Sum(o => o.Total)))
            .OrderByDescending(r => r.Total)
            .ThenBy(r => r.Customer, StringComparer.Ordinal)
            .Take(count)
            .ToList();

    // One row per day, earliest first.
    public IReadOnlyList<DayRow> SalesPerDay() =>
        accepted
            .GroupBy(o => o.Order.Date)
            .Select(g => new DayRow(g.Key, g.Count(), g.Sum(o => o.Total)))
            .OrderBy(r => r.Date)
            .ToList();

    // Products with the most units sold; ties broken by name.
    public IReadOnlyList<ProductRow> BestSellers(int count = 5) =>
        accepted
            .SelectMany(o => o.Order.Lines)
            .GroupBy(line => line.Product, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ProductRow(g.First().Product, g.Sum(line => line.Qty)))
            .OrderByDescending(r => r.Quantity)
            .ThenBy(r => r.Product, StringComparer.Ordinal)
            .Take(count)
            .ToList();

    // Revenue per delivery area, highest first.
    public IReadOnlyList<AreaRow> RevenueByArea() =>
        accepted
            .GroupBy(o => o.Order.Area)
            .Select(g => new AreaRow(g.Key, g.Count(), g.Sum(o => o.Total)))
            .OrderByDescending(r => r.Total)
            .ThenBy(r => r.Area, StringComparer.Ordinal)
            .ToList();
}
