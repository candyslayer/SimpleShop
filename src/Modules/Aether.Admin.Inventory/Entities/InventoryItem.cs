using Aether.Data.Entities;
using Aether.Data.Interfaces;

namespace Aether.Modules.Inventory.Entities;

public sealed class InventoryItem : TenantEntity, IDataScopedEntity
{
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public Guid DeptId { get; set; }
    public Guid? CreatedBy { get; set; }
    public bool Status { get; set; } = true;
}
