namespace RestaurantManagement.Infrustructure.Enums.Inventory;

/// <summary>
/// Reason a stock movement was posted. Ledger rows are append-only; each type
/// changes a location balance and is never rewritten when settings or recipes change.
/// </summary>
public enum StockTransactionType
{
    OpeningBalance = 1,
    Purchase = 2,
    TransferOut = 3,
    TransferIn = 4,
    Consumption = 5,
    Waste = 6,
    Adjustment = 7,
    CountCorrection = 8
}
