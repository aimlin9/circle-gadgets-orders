using CircleGadgets.Models;
using CircleGadgets.Output;
using CircleGadgets.Pricing;

namespace CircleGadgets.Tests;

public class ReportsTests
{
    // Four regular Pickup orders (no fees or discounts) so totals equal subtotals, plus one rejection.
    private static Reports BuildReports()
    {
        var orders = new[]
        {
            TestData.Order(id: "CG-1", customer: "Abena Darko", area: "Pickup", date: "2026-12-02", value: 300m, product: "Car charger", qty: 3),
            TestData.Order(id: "CG-2", customer: "Kojo Frimpong", area: "Pickup", date: "2026-12-01", value: 500m, product: "Bluetooth earbuds", qty: 1),
            TestData.Order(id: "CG-3", customer: "Abena Darko", area: "Pickup", date: "2026-12-01", value: 100m, product: "Phone pouch", qty: 2),
            TestData.Order(id: "CG-4", customer: "Selorm Agbeko", area: "Pickup", date: "2026-12-03", value: 50m, product: "Phone pouch", qty: 5),
        };
        var priced = Checkout.CreateDefault().PriceAll(orders);
        var rejected = new[] { new RejectedOrder(5, "CG-5", ["lines is empty"]) };
        return new Reports(priced, rejected);
    }

    [Fact]
    public void Overview_CountsOrdersAndRevenue()
    {
        var overview = BuildReports().Overview();

        Assert.Equal(new OverviewRow(5, 4, 1, 950m, 237.5m), overview);
    }

    [Fact]
    public void TopCustomers_AndBestSellers_AreRankedHighestFirst()
    {
        var reports = BuildReports();

        Assert.Equal(
            [new CustomerRow("Kojo Frimpong", 1, 500m), new CustomerRow("Abena Darko", 2, 400m), new CustomerRow("Selorm Agbeko", 1, 50m)],
            reports.TopCustomers());
        Assert.Equal(
            [new ProductRow("Phone pouch", 7), new ProductRow("Car charger", 3), new ProductRow("Bluetooth earbuds", 1)],
            reports.BestSellers());
    }

    [Fact]
    public void SalesPerDay_IsSortedByDate_AndRevenueByAreaGroupsAreas()
    {
        var reports = BuildReports();

        Assert.Equal(
            [new DayRow(new DateOnly(2026, 12, 1), 2, 600m), new DayRow(new DateOnly(2026, 12, 2), 1, 300m), new DayRow(new DateOnly(2026, 12, 3), 1, 50m)],
            reports.SalesPerDay());
        Assert.Equal([new AreaRow("Pickup", 4, 950m)], reports.RevenueByArea());
    }

    [Fact]
    public void MarkdownReport_HasEverySectionRejectionsAndOrderBreakdown()
    {
        string markdown = MarkdownReport.Build(BuildReports());

        foreach (string heading in new[] { "## Overview", "## Top 3 Customers", "## Sales per Day",
                     "## Best-Selling Products", "## Revenue by Delivery Area", "## Rejected Orders", "## Order Details" })
            Assert.Contains(heading, markdown);

        Assert.Contains("| 5 | CG-5 | lines is empty |", markdown);
        Assert.Contains("| **Total** | **GHS 500.00** |", markdown);
        Assert.Equal("-GHS 1,234.57", MarkdownReport.Ghs(-1234.567m));
    }
}
