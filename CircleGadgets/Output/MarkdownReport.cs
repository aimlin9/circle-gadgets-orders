using System.Globalization;
using System.Text;
using CircleGadgets.Models;

namespace CircleGadgets.Output;

// Turns the reports into a Markdown document and saves it to disk.
public static class MarkdownReport
{
    // Formats money as GHS with 2 decimal places (rounding happens only here, for display).
    public static string Ghs(decimal amount)
    {
        string number = Math.Abs(amount).ToString("N2", CultureInfo.InvariantCulture);
        return amount < 0 ? $"-GHS {number}" : $"GHS {number}";
    }

    // Builds the full report text.
    public static string Build(Reports reports)
    {
        var md = new StringBuilder();
        var overview = reports.Overview();

        md.AppendLine("# Circle Gadgets - Daily Orders Report");
        md.AppendLine();
        md.AppendLine("Phone accessories shop, Kwame Nkrumah Circle, Accra. All amounts in Ghana cedis (GHS).");
        md.AppendLine();

        // Overview
        md.AppendLine("## Overview");
        md.AppendLine();
        md.AppendLine("| Measure | Value |");
        md.AppendLine("|---|---:|");
        md.AppendLine($"| Orders read | {overview.OrdersRead} |");
        md.AppendLine($"| Accepted | {overview.Accepted} |");
        md.AppendLine($"| Rejected | {overview.Rejected} |");
        md.AppendLine($"| Total revenue | {Ghs(overview.TotalRevenue)} |");
        md.AppendLine($"| Average order value | {Ghs(overview.AverageOrderValue)} |");
        md.AppendLine();

        // Top customers
        md.AppendLine("## Top 3 Customers");
        md.AppendLine();
        md.AppendLine("| # | Customer | Orders | Total spent |");
        md.AppendLine("|---:|---|---:|---:|");
        int rank = 1;
        foreach (var row in reports.TopCustomers())
            md.AppendLine($"| {rank++} | {Cell(row.Customer)} | {row.Orders} | {Ghs(row.Total)} |");
        md.AppendLine();

        // Sales per day
        md.AppendLine("## Sales per Day");
        md.AppendLine();
        md.AppendLine("| Date | Orders | Revenue |");
        md.AppendLine("|---|---:|---:|");
        foreach (var row in reports.SalesPerDay())
            md.AppendLine($"| {row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} | {row.Orders} | {Ghs(row.Total)} |");
        md.AppendLine();

        // Best sellers
        md.AppendLine("## Best-Selling Products (Top 5 by Quantity)");
        md.AppendLine();
        md.AppendLine("| # | Product | Units sold |");
        md.AppendLine("|---:|---|---:|");
        rank = 1;
        foreach (var row in reports.BestSellers())
            md.AppendLine($"| {rank++} | {Cell(row.Product)} | {row.Quantity} |");
        md.AppendLine();

        // Revenue by area
        md.AppendLine("## Revenue by Delivery Area");
        md.AppendLine();
        md.AppendLine("| Area | Orders | Revenue |");
        md.AppendLine("|---|---:|---:|");
        foreach (var row in reports.RevenueByArea())
            md.AppendLine($"| {Cell(row.Area)} | {row.Orders} | {Ghs(row.Total)} |");
        md.AppendLine();

        // Rejected orders
        md.AppendLine("## Rejected Orders");
        md.AppendLine();
        if (reports.Rejected.Count == 0)
        {
            md.AppendLine("No orders were rejected.");
        }
        else
        {
            md.AppendLine("| Position in file | Id | Reasons |");
            md.AppendLine("|---:|---|---|");
            foreach (var rejected in reports.Rejected)
                md.AppendLine($"| {rejected.Position} | {Cell(rejected.Id)} | {Cell(string.Join("; ", rejected.Reasons))} |");
        }
        md.AppendLine();

        // Order details
        md.AppendLine("## Order Details");
        md.AppendLine();
        foreach (var priced in reports.Accepted)
            AppendOrder(md, priced);

        return md.ToString();
    }

    // Saves the report, creating the folder if needed.
    public static void Save(string path, string content)
    {
        string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);
        File.WriteAllText(path, content);
    }

    // Writes one order: its lines, subtotal, each adjustment and the final total.
    private static void AppendOrder(StringBuilder md, PricedOrder priced)
    {
        var order = priced.Order;
        md.AppendLine($"### {Cell(order.Id)} - {Cell(order.Customer)} ({order.CustomerType}, {order.Area}, {order.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)})");
        md.AppendLine();
        md.AppendLine("| Item | Amount |");
        md.AppendLine("|---|---:|");
        foreach (var line in order.Lines)
            md.AppendLine($"| {Cell(line.Product)} x {line.Qty} @ {Ghs(line.Price)} | {Ghs(line.LineTotal)} |");
        md.AppendLine($"| **Subtotal** | **{Ghs(priced.Subtotal)}** |");
        foreach (var adjustment in priced.Adjustments)
            md.AppendLine($"| {Cell(adjustment.Rule)} | {Ghs(adjustment.Amount)} |");
        md.AppendLine($"| **Total** | **{Ghs(priced.Total)}** |");
        md.AppendLine();
    }

    // Escapes characters that would break a Markdown table cell.
    private static string Cell(string text) => text.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
}
