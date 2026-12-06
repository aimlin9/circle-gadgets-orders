using CircleGadgets.Input;
using CircleGadgets.Output;
using CircleGadgets.Pricing;

namespace CircleGadgets;

// Works out the file paths, runs load -> check -> price -> report, and writes progress to a TextWriter.
public static class Runner
{
    public const string SolutionFileName = "CircleGadgets.sln";

    // Runs from the current directory (the normal entry point).
    public static int Run(string[] args, TextWriter output) =>
        Run(args, output, Directory.GetCurrentDirectory());

    // Runs with a given start folder, used when no paths are passed. Returns the exit code.
    public static int Run(string[] args, TextWriter output, string startDirectory)
    {
        if (!TryGetPaths(args, startDirectory, output, out string ordersPath, out string reportPath))
            return 1;

        // Read the file; a missing, empty or non-array file stops the run.
        IReadOnlyList<System.Text.Json.JsonElement> elements;
        try
        {
            elements = OrderLoader.Load(ordersPath);
        }
        catch (OrderFileException ex)
        {
            output.WriteLine($"Error: {ex.Message}");
            return 1;
        }

        // Check, price and report.
        var checkResult = new OrderChecker().CheckAll(elements);
        var priced = Checkout.CreateDefault().PriceAll(checkResult.Accepted);
        var reports = new Reports(priced, checkResult.Rejected);

        WriteOverview(output, reports);

        // Save the Markdown report.
        try
        {
            MarkdownReport.Save(reportPath, MarkdownReport.Build(reports));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            output.WriteLine($"Error: could not save report to {reportPath}: {ex.Message}");
            return 1;
        }

        output.WriteLine($"Report saved to {reportPath}");
        return 0;
    }

    // Uses the two paths given, or falls back to data/ next to CircleGadgets.sln.
    private static bool TryGetPaths(string[] args, string startDirectory, TextWriter output,
        out string ordersPath, out string reportPath)
    {
        ordersPath = reportPath = "";

        if (args.Length >= 2)
        {
            ordersPath = Path.GetFullPath(args[0]);
            reportPath = Path.GetFullPath(args[1]);
            return true;
        }

        if (args.Length == 1)
        {
            output.WriteLine("Usage: dotnet run --project CircleGadgets -- <orders.json> <report.md>");
            output.WriteLine("Give both paths, or none to use data/orders.json and data/report.md.");
            return false;
        }

        // No arguments: look for the solution folder from the start folder, then from the app folder.
        string? root = FindSolutionFolder(startDirectory) ?? FindSolutionFolder(AppContext.BaseDirectory);
        if (root is null)
        {
            output.WriteLine($"Error: could not find {SolutionFileName} above {startDirectory}.");
            output.WriteLine("Usage: dotnet run --project CircleGadgets -- <orders.json> <report.md>");
            return false;
        }

        ordersPath = Path.Combine(root, "data", "orders.json");
        reportPath = Path.Combine(root, "data", "report.md");
        return true;
    }

    // Walks up from a folder until it finds the one holding CircleGadgets.sln.
    public static string? FindSolutionFolder(string startDirectory)
    {
        var folder = new DirectoryInfo(startDirectory);
        while (folder is not null)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
                return folder.FullName;
            folder = folder.Parent;
        }
        return null;
    }

    // Prints the short overview to the console.
    private static void WriteOverview(TextWriter output, Reports reports)
    {
        var overview = reports.Overview();
        output.WriteLine("Circle Gadgets - order summary");
        output.WriteLine($"  Orders read:         {overview.OrdersRead}");
        output.WriteLine($"  Accepted:            {overview.Accepted}");
        output.WriteLine($"  Rejected:            {overview.Rejected}");
        output.WriteLine($"  Total revenue:       {MarkdownReport.Ghs(overview.TotalRevenue)}");
        output.WriteLine($"  Average order value: {MarkdownReport.Ghs(overview.AverageOrderValue)}");
    }
}
