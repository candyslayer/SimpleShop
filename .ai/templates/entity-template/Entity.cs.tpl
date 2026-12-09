using Aether.Data.Entities;
using Aether.Data.Interfaces;

namespace Aether.Modules.__Module__.Entities;

public sealed class __Entity__ : TenantEntity, IDataScopedEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid DeptId { get; set; }
    public Guid? CreatedBy { get; set; }
    public bool Status { get; set; } = true;
}
