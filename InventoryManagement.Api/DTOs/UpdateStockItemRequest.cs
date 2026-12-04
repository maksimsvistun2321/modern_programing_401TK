namespace InventoryManagement.Api.DTOs
{
    public sealed record UpdateStockItemRequest(
        int? Quantity,
        decimal? Price,
        string? Description,
        Guid? WarehouseId = null
    );
}