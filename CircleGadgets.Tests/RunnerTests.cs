namespace CircleGadgets.Tests;

public class RunnerTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("cg-runner-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Run_WithPaths_PrintsOverviewAndSavesReport()
    {
        string ordersPath = Path.Combine(_folder, "orders.json");
        string reportPath = Path.Combine(_folder, "out", "report.md");
        File.WriteAllText(ordersPath, $"[{TestData.ValidOrderJson}, {{ \"id\": \"CG-2\" }}]");
        var output = new StringWriter();

        int exitCode = Runner.Run([ordersPath, reportPath], output);

        Assert.Equal(0, exitCode);
        Assert.Contains("Accepted:            1", output.ToString());
        Assert.Contains("Rejected:            1", output.ToString());
        Assert.True(File.Exists(reportPath));
        Assert.Contains("# Circle Gadgets", File.ReadAllText(reportPath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not json at all")]
    public void Run_WithMissingOrBrokenFile_PrintsErrorAndReturnsOne(string? content)
    {
        string ordersPath = Path.Combine(_folder, "orders.json");
        if (content is not null)
            File.WriteAllText(ordersPath, content);
        var output = new StringWriter();

        int exitCode = Runner.Run([ordersPath, Path.Combine(_folder, "report.md")], output);

        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error:", output.ToString());
        Assert.False(File.Exists(Path.Combine(_folder, "report.md")));
    }

    [Fact]
    public void Run_WithNoArguments_FindsSolutionFolderFromBinFolder()
    {
        // Mimic Visual Studio: start deep inside bin/Debug/net10.0 below the solution folder.
        File.WriteAllText(Path.Combine(_folder, "CircleGadgets.sln"), "");
        Directory.CreateDirectory(Path.Combine(_folder, "data"));
        File.WriteAllText(Path.Combine(_folder, "data", "orders.json"), $"[{TestData.ValidOrderJson}]");
        string binFolder = Directory.CreateDirectory(Path.Combine(_folder, "CircleGadgets", "bin", "Debug", "net10.0")).FullName;

        int exitCode = Runner.Run([], new StringWriter(), binFolder);

        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(Path.Combine(_folder, "data", "report.md")));
    }
}
