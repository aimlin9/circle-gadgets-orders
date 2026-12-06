using System.Globalization;
using System.Text.Json;
using CircleGadgets.Models;

namespace CircleGadgets.Tests;

// Small helpers for building test orders and JSON.
internal static class TestData
{
    // Builds a valid order with one line of the given value.
    public static Order Order(string id = "CG-1", string customer = "Nana Adjei", string type = "Regular",
        string area = "Circle", string date = "2026-12-01", decimal value = 100m, string product = "Phone pouch", int qty = 1) =>
        new(id, customer, type, area, DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture),
            [new OrderLine(product, qty, value / qty)]);

    // Parses a JSON snippet into an element.
    public static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();

    // A valid order as JSON text.
    public const string ValidOrderJson = """
        { "id": "CG-1", "customer": "Abena Darko", "customerType": "Student", "area": "Osu", "date": "2026-12-01",
          "lines": [ { "product": "Type-C fast charger", "qty": 2, "price": 120.00 } ] }
        """;
}
