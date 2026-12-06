using CircleGadgets.Input;

namespace CircleGadgets.Tests;

public class OrderCheckerTests
{
    private const string Line = """{ "product": "Phone pouch", "qty": 1, "price": 45 }""";

    // Builds an order JSON from the given fields, so each test can break just one thing.
    private static string OrderJson(string id = "\"CG-1\"", string customer = "\"Nana Adjei\"", string type = "\"Regular\"",
        string area = "\"Circle\"", string date = "\"2026-12-01\"", string lines = "[" + Line + "]")
    {
        var parts = new List<string>();
        if (id != "") parts.Add($"\"id\": {id}");
        if (customer != "") parts.Add($"\"customer\": {customer}");
        if (type != "") parts.Add($"\"customerType\": {type}");
        if (area != "") parts.Add($"\"area\": {area}");
        if (date != "") parts.Add($"\"date\": {date}");
        if (lines != "") parts.Add($"\"lines\": {lines}");
        return "{" + string.Join(", ", parts) + "}";
    }

    [Fact]
    public void Check_AcceptsAValidOrder()
    {
        var (order, _, reasons) = new OrderChecker().Check(TestData.Json(TestData.ValidOrderJson));

        Assert.Empty(reasons);
        Assert.NotNull(order);
        Assert.Equal("CG-1", order.Id);
        Assert.Equal(new DateOnly(2026, 12, 1), order.Date);
        Assert.Equal(240m, order.Subtotal);
    }

    [Theory]
    [InlineData("id", "id is missing")]
    [InlineData("customerBlank", "customer is blank")]
    [InlineData("customerMissing", "customer is missing")]
    [InlineData("type", "customerType 'VIP' is not one of")]
    [InlineData("area", "area 'Tema' is not one of")]
    [InlineData("dateMissing", "date is missing")]
    [InlineData("dateFake", "date '2026-02-30' is not a real date")]
    [InlineData("linesMissing", "lines is missing")]
    [InlineData("linesEmpty", "lines is empty")]
    [InlineData("qtyZero", "line 1: qty must be more than 0")]
    [InlineData("qtyNegative", "line 1: qty must be more than 0")]
    [InlineData("priceNegative", "line 1: price cannot be negative")]
    [InlineData("priceText", "line 1: price has the wrong type")]
    [InlineData("qtyDecimal", "line 1: qty has the wrong type")]
    [InlineData("idNumber", "id has the wrong type")]
    public void Check_RejectsEachKindOfBadData(string problem, string expectedReason)
    {
        string json = problem switch
        {
            "id" => OrderJson(id: ""),
            "customerBlank" => OrderJson(customer: "\"   \""),
            "customerMissing" => OrderJson(customer: ""),
            "type" => OrderJson(type: "\"VIP\""),
            "area" => OrderJson(area: "\"Tema\""),
            "dateMissing" => OrderJson(date: ""),
            "dateFake" => OrderJson(date: "\"2026-02-30\""),
            "linesMissing" => OrderJson(lines: ""),
            "linesEmpty" => OrderJson(lines: "[]"),
            "qtyZero" => OrderJson(lines: """[{ "product": "Car charger", "qty": 0, "price": 85 }]"""),
            "qtyNegative" => OrderJson(lines: """[{ "product": "Car charger", "qty": -2, "price": 85 }]"""),
            "priceNegative" => OrderJson(lines: """[{ "product": "Car charger", "qty": 1, "price": -5 }]"""),
            "priceText" => OrderJson(lines: """[{ "product": "Car charger", "qty": 1, "price": "fifty" }]"""),
            "qtyDecimal" => OrderJson(lines: """[{ "product": "Car charger", "qty": 1.5, "price": 85 }]"""),
            "idNumber" => OrderJson(id: "501"),
            _ => throw new ArgumentException(problem),
        };

        var (order, _, reasons) = new OrderChecker().Check(TestData.Json(json));

        Assert.Null(order);
        Assert.Contains(reasons, r => r.StartsWith(expectedReason));
    }

    [Fact]
    public void CheckAll_RejectsRepeatedIdButKeepsTheFirst()
    {
        var elements = new[] { TestData.Json(OrderJson()), TestData.Json(OrderJson()) };

        var result = new OrderChecker().CheckAll(elements);

        Assert.Single(result.Accepted);
        var rejected = Assert.Single(result.Rejected);
        Assert.Equal(2, rejected.Position);
        Assert.Contains("id 'CG-1' is repeated", rejected.Reasons);
    }

    [Fact]
    public void CheckAll_ListsEveryReasonAndKeepsGoodOrders()
    {
        // One order with three problems sits between two good ones.
        var elements = new[]
        {
            TestData.Json(OrderJson(id: "\"CG-1\"")),
            TestData.Json(OrderJson(id: "\"CG-2\"", customer: "\"\"", area: "\"Tema\"",
                lines: """[{ "product": "Car charger", "qty": 1, "price": "fifty" }]""")),
            TestData.Json(OrderJson(id: "\"CG-3\"")),
            TestData.Json("\"not an order\""),
        };

        var result = new OrderChecker().CheckAll(elements);

        Assert.Equal(["CG-1", "CG-3"], result.Accepted.Select(o => o.Id));
        Assert.Equal(3, result.Rejected[0].Reasons.Count);
        Assert.Equal("(no id)", result.Rejected[1].Id);
    }
}
