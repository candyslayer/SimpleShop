namespace Aether.Modules.Marketing.Dtos;

public sealed record AdminCouponSaveRequest(
    string Name,
    decimal Money,
    bool IsLimited,
    int Total,
    int UseType,
    string? PrimaryKey,
    decimal MinPrice,
    DateTimeOffset ReceiveStartTime,
    DateTimeOffset? ReceiveEndTime,
    bool IsFixedTime,
    DateTimeOffset? UseStartTime,
    DateTimeOffset? UseEndTime,
    int Day,
    int Type,
    int Sort,
    bool Status);

public sealed record AdminCouponDetailDto(
    Guid Id,
    string Name,
    decimal Money,
    bool IsLimited,
    int Total,
    int LastTotal,
    int UseType,
    string PrimaryKey,
    decimal MinPrice,
    DateTimeOffset ReceiveStartTime,
    DateTimeOffset? ReceiveEndTime,
    bool IsFixedTime,
    DateTimeOffset? UseStartTime,
    DateTimeOffset? UseEndTime,
    int Day,
    int Type,
    int Sort,
    bool Status,
    DateTimeOffset CreatedAt);

public sealed record AdminCouponUserDto(
    Guid Id,
    Guid CouponId,
    Guid UserId,
    string Name,
    decimal Money,
    decimal MinPrice,
    string Type,
    int Status,
    DateTimeOffset? StartTime,
    DateTimeOffset? EndTime,
    DateTimeOffset? UseTime,
    DateTimeOffset CreatedAt);
