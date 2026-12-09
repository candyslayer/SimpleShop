namespace Aether.Modules.__Module__.Dtos;

public sealed record __Entity__Dto(
    Guid Id,
    string Code,
    string Name,
    Guid DeptId,
    Guid? CreatedBy,
    bool Status,
    long Version);

public sealed record Create__Entity__Request(
    string Code,
    string Name,
    Guid DeptId);

public sealed record Update__Entity__Request(
    string Name,
    Guid DeptId,
    bool Status,
    long Version);
