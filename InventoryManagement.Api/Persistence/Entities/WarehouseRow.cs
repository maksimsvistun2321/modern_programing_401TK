namespace InventoryManagement.Api.Persistence.Entities
{
    public class WarehouseRow
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public List<StockItemRow> StockItems { get; set; } = new();
    }
}
