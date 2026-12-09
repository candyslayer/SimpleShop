namespace Aether.Modules.Member.Dtos;

public sealed record AdminUserListItemDto(
    Guid Id,
    string Account,
    string Nickname,
    string Avatar,
    string Phone,
    string RealName,
    decimal NowMoney,
    decimal BrokeragePrice,
    int Integral,
    int Experience,
    int Level,
    string GroupId,
    string TagId,
    int Status,
    bool IsPromoter,
    int PayCount,
    int SpreadCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginTime);

public sealed record AdminUserUpdateRequest(string? RealName, string? Phone, string? Birthday, string? CardId, string? Mark, int? Status, bool? IsPromoter, string? Addres, int? Level);
public sealed record AdminUserTopDetailDto(AdminUserListItemDto User, decimal Balance, int IntegralCount, int MounthOrderCount, decimal MounthOrderPrice, int TotalOrderCount, decimal TotalOrderPrice);

public sealed record AdminUserGroupDto(Guid Id, string GroupName);
public sealed record AdminUserGroupRequest(string GroupName);

public sealed record AdminUserTagDto(Guid Id, string Name);
public sealed record AdminUserTagRequest(string Name);

public sealed record AdminUserBillDto(Guid Id, Guid UserId, string LinkId, int Pm, string Title, string Category, string Type, decimal Number, decimal Balance, string Mark, int Status, DateTimeOffset CreatedAt);
