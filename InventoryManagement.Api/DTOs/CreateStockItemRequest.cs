namespace InventoryManagement.Api.DTOs
{
    public sealed record CreateStockItemRequest(
        string Name,
        string SKU,
        string? Description,
        int Quantity,
        decimal Price,
        Guid? WarehouseId = null,
        string? WarehouseName = null
    );
}
