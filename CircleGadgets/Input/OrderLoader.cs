using System.Text.Json;

namespace CircleGadgets.Input;

// Reads the orders file and hands back each order as its own raw JSON element.
public static class OrderLoader
{
    public static IReadOnlyList<JsonElement> Load(string path)
    {
        // The whole file must exist and have something in it.
        if (!File.Exists(path))
            throw new OrderFileException($"Orders file not found: {path}");

        string text = File.ReadAllText(path);
        if (string.IsNullOrWhiteSpace(text))
            throw new OrderFileException($"Orders file is empty: {path}");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException ex)
        {
            throw new OrderFileException($"Orders file is not valid JSON: {ex.Message}");
        }

        using (document)
        {
            // The top level must be a list of orders.
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                throw new OrderFileException("Orders file must contain a JSON array of orders.");

            // Clone each order so it outlives the document and can be checked on its own.
            return document.RootElement.EnumerateArray().Select(element => element.Clone()).ToList();
        }
    }
}
