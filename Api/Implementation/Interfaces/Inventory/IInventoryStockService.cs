using RestaurantManagement.Implementation.Dtos.Inventory;
using RestaurantManagement.Infrustructure.Common.Responses;

namespace RestaurantManagement.Implementation.Interfaces.Inventory;

public interface IInventoryStockService
{
    Task<PurchaseReceiptDto> RecordPurchaseAsync(RecordPurchaseRequest request, CancellationToken ct = default);
    Task<PagedResponse<PurchaseReceiptDto>> GetPurchasesAsync(PurchasesQuery query, CancellationToken ct = default);

    Task<StockTransferDto> CreateTransferAsync(CreateTransferRequest request, CancellationToken ct = default);
    Task<PagedResponse<StockTransferDto>> GetTransfersAsync(TransfersQuery query, CancellationToken ct = default);
}
