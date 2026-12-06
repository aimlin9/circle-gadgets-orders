# Circle Gadgets - Order Processing

[![CI](https://github.com/aimlin9/circle-gadgets-orders/actions/workflows/ci.yml/badge.svg)](https://github.com/aimlin9/circle-gadgets-orders/actions/workflows/ci.yml)

GitHub Actions CI builds and tests the project on every push and pull request to `main`.

A C# .NET 10 console app for **Circle Gadgets**, a phone accessories shop at Kwame Nkrumah Circle, Accra.

It reads a day's (or a few days') orders from a JSON file, prices each one, safely skips bad orders and
records why, builds reports with LINQ, prints a short overview to the console and saves the full report
as a Markdown file.

## How to run

You need the .NET 10 SDK (or a newer SDK with the .NET 10 runtime installed).

```powershell
dotnet run --project CircleGadgets -- data/orders.json data/report.md
```

With no arguments the app walks up from the current folder until it finds the folder holding
`CircleGadgets.sln`, then uses `data/orders.json` and `data/report.md` there. This works from the
terminal and from Visual Studio (where the working folder is `CircleGadgets/bin/Debug/net10.0`).

```powershell
dotnet run --project CircleGadgets
```

Exit codes: `0` when the report is saved, `1` when the orders file is missing, empty, not valid JSON,
not a JSON array, when only one path is given, or when the report cannot be saved.

Example console output:

```text
Circle Gadgets - order summary
  Orders read:         18
  Accepted:            12
  Rejected:            6
  Total revenue:       GHS 5,262.20
  Average order value: GHS 438.52
Report saved to ...\data\report.md
```

## How to test

```powershell
dotnet test
```

The xUnit project has 21 test methods (51 test cases with `[Theory]` data) covering every pricing rule,
each kind of bad data, the JSON loader, each report, and the `Runner` end to end using a `StringWriter`
and temp files.

## Input format

`data/orders.json` is a JSON array. Each order looks like:

```json
{
  "id": "CG-501",
  "customer": "Abena Darko",
  "customerType": "Regular",
  "area": "Osu",
  "date": "2026-12-01",
  "lines": [
    { "product": "Oraimo 20000mAh power bank", "qty": 1, "price": 350.00 },
    { "product": "iPhone screen guard", "qty": 2, "price": 60.00 }
  ]
}
```

## Folder structure and why

```text
CircleGadgets.sln
CircleGadgets/                 console app
  Program.cs                   thin entry point: calls Runner
  Runner.cs                    works out file paths, runs every step, writes to a TextWriter
  Models/                      plain data records: Order, OrderLine, PricedOrder, RejectedOrder, Adjustment
  Input/                       OrderLoader (reads the JSON file), OrderChecker (validates each order),
                               CheckResult, OrderFileException
  Pricing/                     IPriceRule, PriceContext, StudentDiscount, LoyaltyDiscount, DeliveryCharge, Checkout
  Output/                      Reports (LINQ queries), ReportRows (report row records),
                               MarkdownReport (formats and saves the report)
CircleGadgets.Tests/           xUnit tests, one file per area
data/
  orders.json                  sample orders: 18 orders over 1-5 December 2026
  report.md                    report generated from the sample data
```

Each folder is one stage of the pipeline: **load -> check -> price -> report**. Each class has one job,
so it can be read and tested on its own. `Runner` writes to a `TextWriter` instead of `Console`
directly so tests can capture its output with a `StringWriter`. Only two projects are used to keep things
simple.

## Pricing rules (applied in this order)

All money is `decimal`, in Ghana cedis (GHS).

1. **Subtotal** - line total = qty x price; subtotal = sum of line totals.
2. **Student discount** - 8% off the subtotal when `customerType` is `Student`.
3. **Loyalty discount** - from a customer's 3rd valid order onwards, GHS 15 off. Orders are counted in
   date order, then by id. The discount never takes the total below 0.
4. **Delivery fee** - Pickup 0, Circle 10, Osu 15, Madina 25, Kasoa 35. If the total after discounts is
   **over** GHS 1,000, delivery is free.

Each rule is its own class implementing `IPriceRule` (one method: `Apply`). `Checkout` runs the rules
from a list, in order, passing each one the running total, and records every adjustment (rule name and
amount) so the report can show exactly how each total was reached.

The sample data triggers every rule: student discounts (CG-502, CG-506, CG-507, CG-510, CG-511),
loyalty on a 3rd order (CG-508 for Abena Darko, CG-510 for Adjoa Ansah, who also gets the student
discount), every delivery area, free delivery (CG-503 at GHS 1,250) and a near miss (CG-511: subtotal
GHS 1,050 but GHS 966 after the student discount, so delivery is still charged).

## What counts as bad data

An order is skipped (never crashing the app) and **every** reason is listed when:

- `id` is missing, blank or not text, or is repeated (the first order with that id is kept, later ones are rejected)
- `customer` is missing, blank or not text
- `customerType` is not `Regular` or `Student`
- `area` is not `Circle`, `Osu`, `Madina`, `Kasoa` or `Pickup`
- `date` is missing or not a real date in `yyyy-MM-dd` form (e.g. `2026-12-32`)
- `lines` is missing, not an array, or empty
- any line has a missing or blank `product`, a `qty` of 0 or less, or a negative `price`
- any field has the wrong type (e.g. `"price": "fifty"`, `"qty": 1.5`, `"id": 501`)
- the order itself is not a JSON object

The file is parsed once with `JsonDocument` and each order element is then checked on its own, so one
badly typed order cannot break the rest (unlike deserialising the whole array into objects, which fails
on the first bad value).

If the **file** is missing, empty, not valid JSON or not a JSON array, the app prints a clear
`Error: ...` message and exits with code 1.

## Sample of the report

```markdown
## Top 3 Customers

| # | Customer | Orders | Total spent |
|---:|---|---:|---:|
| 1 | Kojo Frimpong | 1 | GHS 1,250.00 |
| 2 | Abena Darko | 3 | GHS 1,245.00 |
| 3 | Selorm Agbeko | 2 | GHS 1,134.00 |

## Rejected Orders

| Position in file | Id | Reasons |
|---:|---|---|
| 10 | CG-514 | line 1: price has the wrong type (expected a number, got "fifty") |
| 17 | CG-505 | id 'CG-505' is repeated |

### CG-510 - Adjoa Ansah (Student, Pickup, 2026-12-04)

| Item | Amount |
|---|---:|
| Oraimo 20000mAh power bank x 1 @ GHS 350.00 | GHS 350.00 |
| Type-C fast charger x 1 @ GHS 120.00 | GHS 120.00 |
| **Subtotal** | **GHS 470.00** |
| Student discount (8%) | -GHS 37.60 |
| Loyalty discount (order #3) | -GHS 15.00 |
| Delivery (Pickup) | GHS 0.00 |
| **Total** | **GHS 417.40** |
```

See [data/report.md](data/report.md) for the full report.

## Assumptions

- **Revenue includes delivery fees.** Total revenue, sales per day, revenue by area and customer totals all
  use each order's final total (after discounts and delivery).
- **Free delivery is strictly over GHS 1,000**, checked on the total *after* discounts. Exactly GHS 1,000.00
  still pays delivery.
- **Student discount is worked out on the subtotal**, then loyalty is taken off the discounted total.
- **Loyalty counts only accepted orders.** Rejected orders do not move a customer closer to their 3rd order.
  Customers are matched by name (trimmed, case-insensitive), as there is no customer id.
- **Ordering by id uses plain text order** (ordinal), so `CG-99` sorts after `CG-100`. Fine for ids of the same length.
- **Repeated ids:** the first order with an id is kept; later ones are rejected, even if the earlier one
  was itself rejected for another reason.
- **Allowed values are exact and case-sensitive** (`Student`, not `student`). Text fields are trimmed of
  leading/trailing spaces before checking.
- **Delivery is always shown as an adjustment**, even when it is GHS 0 (Pickup or free delivery), so the
  report explains why there is no fee.
- **Money is never rounded during calculation**; it is rounded to 2 decimal places only when displayed
  (`CultureInfo.InvariantCulture`, e.g. `GHS 1,234.50`).
- `qty` must be a whole JSON number and `price` a JSON number; numbers written as text (`"2"`) are treated
  as the wrong type.
- Only one path on the command line is treated as a usage error: give both paths or none.
- Unknown extra fields in an order are ignored.

## Known limitations

- The whole file is read into memory, which is fine for a day's orders but not for very large files.
- Customers are identified by name only, so two different people with the same name are counted as one,
  and a typo in a name splits one customer into two.
- Loyalty only looks at the orders in the current file; there is no history from earlier days.
- Ties in "Top 3 customers" and "Best-selling products" are broken alphabetically, so a tied item may be
  left out of the top list.
- Prices and fees are fixed in code (no configuration file).
- The report is overwritten on each run.
