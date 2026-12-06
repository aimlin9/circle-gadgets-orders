namespace CircleGadgets.Output;

// Headline numbers for the day's orders.
public sealed record OverviewRow(int OrdersRead, int Accepted, int Rejected, decimal TotalRevenue, decimal AverageOrderValue);

// How much one customer spent over all their accepted orders.
public sealed record CustomerRow(string Customer, int Orders, decimal Total);

// Sales on one day.
public sealed record DayRow(DateOnly Date, int Orders, decimal Total);

// How many units of one product were sold.
public sealed record ProductRow(string Product, int Quantity);

// Revenue from one delivery area.
public sealed record AreaRow(string Area, int Orders, decimal Total);
