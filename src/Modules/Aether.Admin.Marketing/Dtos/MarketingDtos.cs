namespace Aether.Modules.Marketing.Dtos;

public sealed record CouponDto(
    Guid Id,
    string Name,
    decimal Money,
    decimal MinPrice,
    int UseType,
    bool IsLimited,
    int LastTotal,
    DateTimeOffset? UseStartTime,
    DateTimeOffset? UseEndTime,
    int Day,
    bool IsUse);

public sealed record CouponUserDto(
    Guid Id,
    Guid CouponId,
    string Name,
    decimal Money,
    decimal MinPrice,
    int Status,
    int UseType,
    DateTimeOffset? StartTime,
    DateTimeOffset? EndTime);

public sealed record CouponReceiveRequest(Guid[] CouponId);
