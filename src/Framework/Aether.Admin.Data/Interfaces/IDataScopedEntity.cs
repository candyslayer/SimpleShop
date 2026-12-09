namespace Aether.Data.Interfaces;

public interface ITenantScoped
{
    Guid TenantId { get; }
}

public interface IDeptScoped : ITenantScoped
{
    Guid DeptId { get; }
}

public interface IDataScopedEntity : ITenantScoped
{
    Guid DeptId { get; }
    Guid? CreatedBy { get; }
}
