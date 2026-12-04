using InventoryManagement.Domain.Enums;

namespace InventoryManagement.Api.Persistence.Entities
{
    public class StockItemRow
    {
        public Guid Id { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public StockStatus Status { get; set; }
        public Guid? WarehouseId { get; set; }
        public WarehouseRow? Warehouse { get; set; }
    }
}
