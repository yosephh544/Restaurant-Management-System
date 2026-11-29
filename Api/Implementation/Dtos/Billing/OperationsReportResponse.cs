namespace RestaurantManagement.Implementation.Dtos.Billing;

public class OperationsTopItem
{
    public Guid MenuItemId { get; init; }
    public string Name { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public int Orders { get; init; }
}

public class OperationsMenuItem
{
    public Guid MenuItemId { get; init; }
    public string Name { get; init; } = string.Empty;
}

public class OperationsReportResponse
{
    /// <summary>Local hour (0–23) with the most non-cancelled orders in the period.</summary>
    public int? PeakHour { get; init; }
    public int PeakHourOrders { get; init; }

    /// <summary>Local calendar day (yyyy-MM-dd) with the most non-cancelled orders.</summary>
    public string? PeakDay { get; init; }
    public int PeakDayOrders { get; init; }

    public int ItemsSold { get; init; }
    public int NeverOrderedCount { get; init; }

    public List<OperationsTopItem> TopItems { get; init; } = new();
    public List<OperationsMenuItem> NeverOrderedItems { get; init; } = new();

    public DateTime? PeriodFrom { get; init; }
    public DateTime? PeriodTo { get; init; }
}
