using System.Globalization;
using System.Text.Json;
using CircleGadgets.Models;
using CircleGadgets.Pricing;

namespace CircleGadgets.Input;

// Checks each raw JSON order and turns it into an Order, or records every reason it is bad.
public sealed class OrderChecker
{
    // The customer types the shop knows about (exact spelling).
    public static readonly IReadOnlyList<string> CustomerTypes = ["Regular", "Student"];

    // Ids already seen in this file, so repeats can be caught.
    private readonly HashSet<string> _seenIds = new(StringComparer.Ordinal);

    // Checks all orders in file order; the first use of an id wins, later repeats are rejected.
    public CheckResult CheckAll(IReadOnlyList<JsonElement> elements)
    {
        var accepted = new List<Order>();
        var rejected = new List<RejectedOrder>();

        for (int i = 0; i < elements.Count; i++)
        {
            var (order, id, reasons) = Check(elements[i]);
            if (order is not null)
                accepted.Add(order);
            else
                rejected.Add(new RejectedOrder(i + 1, id ?? "(no id)", reasons));
        }

        return new CheckResult(accepted, rejected);
    }

    // Checks one order. Returns the Order when valid, otherwise null plus all reasons.
    public (Order? Order, string? Id, List<string> Reasons) Check(JsonElement element)
    {
        var reasons = new List<string>();

        // An order must be a JSON object to have fields at all.
        if (element.ValueKind != JsonValueKind.Object)
        {
            reasons.Add($"order must be a JSON object, not {element.ValueKind}");
            return (null, null, reasons);
        }

        // Id: required, text, and not used before.
        string? id = ReadText(element, "id", reasons);
        if (id is not null && !_seenIds.Add(id))
            reasons.Add($"id '{id}' is repeated");

        // Customer: required, text, not blank.
        string? customer = ReadText(element, "customer", reasons);

        // Customer type and area must be one of the allowed values.
        string? customerType = ReadText(element, "customerType", reasons);
        if (customerType is not null && !CustomerTypes.Contains(customerType))
            reasons.Add($"customerType '{customerType}' is not one of: {string.Join(", ", CustomerTypes)}");

        string? area = ReadText(element, "area", reasons);
        if (area is not null && !DeliveryCharge.Fees.ContainsKey(area))
            reasons.Add($"area '{area}' is not one of: {string.Join(", ", DeliveryCharge.Fees.Keys)}");

        // Date: required, real calendar date in yyyy-MM-dd form.
        DateOnly? date = null;
        string? dateText = ReadText(element, "date", reasons);
        if (dateText is not null)
        {
            if (DateOnly.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                date = parsed;
            else
                reasons.Add($"date '{dateText}' is not a real date in yyyy-MM-dd form");
        }

        // Lines: required, a non-empty array of good lines.
        var lines = ReadLines(element, reasons);

        if (reasons.Count > 0)
            return (null, id, reasons);

        var order = new Order(id!, customer!, customerType!, area!, date!.Value, lines);
        return (order, id, reasons);
    }

    // Reads the lines array and checks every line in it.
    private static List<OrderLine> ReadLines(JsonElement element, List<string> reasons)
    {
        var lines = new List<OrderLine>();

        if (!element.TryGetProperty("lines", out var linesElement) || linesElement.ValueKind == JsonValueKind.Null)
        {
            reasons.Add("lines is missing");
            return lines;
        }
        if (linesElement.ValueKind != JsonValueKind.Array)
        {
            reasons.Add($"lines has the wrong type (expected an array, got {linesElement.ValueKind})");
            return lines;
        }
        if (linesElement.GetArrayLength() == 0)
        {
            reasons.Add("lines is empty");
            return lines;
        }

        int number = 0;
        foreach (var lineElement in linesElement.EnumerateArray())
        {
            number++;
            var line = ReadLine(lineElement, number, reasons);
            if (line is not null)
                lines.Add(line);
        }
        return lines;
    }

    // Reads one line: product text, whole-number qty above 0, price not negative.
    private static OrderLine? ReadLine(JsonElement lineElement, int number, List<string> reasons)
    {
        string prefix = $"line {number}: ";
        if (lineElement.ValueKind != JsonValueKind.Object)
        {
            reasons.Add($"{prefix}must be a JSON object, not {lineElement.ValueKind}");
            return null;
        }

        int before = reasons.Count;
        string? product = ReadText(lineElement, "product", reasons, prefix);

        // Qty must be a whole JSON number greater than zero.
        int qty = 0;
        if (!lineElement.TryGetProperty("qty", out var qtyElement) || qtyElement.ValueKind == JsonValueKind.Null)
            reasons.Add($"{prefix}qty is missing");
        else if (qtyElement.ValueKind != JsonValueKind.Number || !qtyElement.TryGetInt32(out qty))
            reasons.Add($"{prefix}qty has the wrong type (expected a whole number, got {qtyElement.GetRawText()})");
        else if (qty <= 0)
            reasons.Add($"{prefix}qty must be more than 0 (got {qty})");

        // Price must be a JSON number that is zero or more.
        decimal price = 0;
        if (!lineElement.TryGetProperty("price", out var priceElement) || priceElement.ValueKind == JsonValueKind.Null)
            reasons.Add($"{prefix}price is missing");
        else if (priceElement.ValueKind != JsonValueKind.Number || !priceElement.TryGetDecimal(out price))
            reasons.Add($"{prefix}price has the wrong type (expected a number, got {priceElement.GetRawText()})");
        else if (price < 0)
            reasons.Add($"{prefix}price cannot be negative (got {price.ToString(CultureInfo.InvariantCulture)})");

        return reasons.Count == before ? new OrderLine(product!, qty, price) : null;
    }

    // Reads a required, non-blank text field; adds a reason and returns null if it is not usable.
    private static string? ReadText(JsonElement element, string name, List<string> reasons, string prefix = "")
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null)
        {
            reasons.Add($"{prefix}{name} is missing");
            return null;
        }
        if (value.ValueKind != JsonValueKind.String)
        {
            reasons.Add($"{prefix}{name} has the wrong type (expected text, got {value.GetRawText()})");
            return null;
        }

        string text = value.GetString()!.Trim();
        if (text.Length == 0)
        {
            reasons.Add($"{prefix}{name} is blank");
            return null;
        }
        return text;
    }
}
