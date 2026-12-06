using CircleGadgets.Input;

namespace CircleGadgets.Tests;

public class OrderLoaderTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("cg-loader-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // Writes text to a temp file and returns its path.
    private string WriteFile(string text)
    {
        string path = Path.Combine(_folder, "orders.json");
        File.WriteAllText(path, text);
        return path;
    }

    [Fact]
    public void Load_ThrowsClearErrorWhenFileIsMissing()
    {
        var ex = Assert.Throws<OrderFileException>(() => OrderLoader.Load(Path.Combine(_folder, "nope.json")));

        Assert.Contains("not found", ex.Message);
    }

    [Theory]
    [InlineData("", "empty")]
    [InlineData("   \n ", "empty")]
    [InlineData("[ { \"id\": \"CG-1\", ", "not valid JSON")]
    [InlineData("{ \"id\": \"CG-1\" }", "JSON array")]
    public void Load_ThrowsClearErrorForUnusableFile(string text, string expectedMessage)
    {
        var ex = Assert.Throws<OrderFileException>(() => OrderLoader.Load(WriteFile(text)));

        Assert.Contains(expectedMessage, ex.Message);
    }

    [Fact]
    public void Load_ReturnsEachOrderSeparatelyEvenWhenOneIsBadlyTyped()
    {
        string path = WriteFile($"[{TestData.ValidOrderJson}, {{ \"id\": 42, \"lines\": \"oops\" }}]");

        var elements = OrderLoader.Load(path);
        var result = new OrderChecker().CheckAll(elements);

        Assert.Equal(2, elements.Count);
        Assert.Single(result.Accepted);
        Assert.Single(result.Rejected);
    }
}
