namespace InventoryManagement.Api.DTOs
{
    public sealed record StockItemResponse(
        Guid Id,
        Guid WarehouseId,
        string WarehouseName,
        string SKU,
        string Name,
        string? Description,
        int Quantity,
        decimal Price,
        string Status
    );
}
