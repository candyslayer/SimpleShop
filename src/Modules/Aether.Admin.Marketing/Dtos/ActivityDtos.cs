namespace Aether.Modules.Marketing.Dtos;

// Seckill
public sealed record SeckillTimeSlotDto(Guid Id, string Name, int StartTime, int EndTime, string Img, int Status, string TimeText);
public sealed record SeckillItemDto(
    Guid Id, Guid ProductId, Guid TimeId, string Title, string Info, string Image,
    decimal Price, decimal OtPrice, int Stock, int Sales, int Quota, int Num,
    DateTimeOffset StartTime, DateTimeOffset StopTime, bool Status);
public sealed record SeckillIndexDto(SeckillTimeSlotDto? CurrentSlot, List<SeckillItemDto> Items);
public sealed record SeckillDetailDto(SeckillItemDto ProductInfo, List<string> SliderImages, string Description);

public sealed record AdminSeckillMangerSaveRequest(Guid? Id, string Name, int StartTime, int EndTime, string? Img, string? SilderImgs, int Sort, bool Status);
public sealed record AdminSeckillSaveRequest(
    Guid? Id, Guid ProductId, Guid TimeId, string Title, string? Info, string Image, string? Images,
    decimal Price, decimal OtPrice, decimal Cost, int Stock, int Quota, int Num,
    DateTimeOffset StartTime, DateTimeOffset StopTime, bool Status, int Sort, string? Description);

// Combination
public sealed record CombinationItemDto(
    Guid Id, Guid ProductId, string Title, string Info, string Image,
    decimal Price, decimal OtPrice, int Stock, int Sales, int People, int EffectiveTime,
    DateTimeOffset StartTime, DateTimeOffset StopTime, bool IsHost, bool IsShow);
public sealed record PinkRecordDto(Guid Id, Guid Cid, Guid Uid, string Nickname, string Avatar, int People, int LackCount, DateTimeOffset StopTime, int Status);
public sealed record CombinationIndexDto(List<CombinationItemDto> Items, int TotalPeople);
public sealed record CombinationDetailDto(CombinationItemDto ProductInfo, List<string> SliderImages, string Description, List<PinkRecordDto> PinkList);
public sealed record CombinationPinkDetailDto(CombinationItemDto ProductInfo, PinkRecordDto PinkInfo, List<PinkRecordDto> Members);
public sealed record CombinationRemoveRequest(Guid PinkId, Guid Cid);

public sealed record AdminCombinationSaveRequest(
    Guid? Id, Guid ProductId, string Title, string? Info, string Image, string? Images,
    decimal Price, decimal OtPrice, decimal Cost, int Stock, int People, int EffectiveTime,
    DateTimeOffset StartTime, DateTimeOffset StopTime, bool IsHost, bool IsShow, int Sort, string? Description);

// Bargain
public sealed record BargainItemDto(
    Guid Id, Guid ProductId, string Title, string Info, string Image,
    decimal Price, decimal MinPrice, int BargainNum, int Stock, int Sales,
    DateTimeOffset StartTime, DateTimeOffset StopTime, bool Status);
public sealed record BargainHelpDto(Guid Id, Guid Uid, string Nickname, string Avatar, decimal Price, DateTimeOffset CreatedAt);
public sealed record BargainUserDto(
    Guid Id, Guid BargainId, Guid Uid, decimal BargainPrice, decimal BargainPriceMin,
    decimal CutPrice, decimal RemainPrice, int Status, List<BargainHelpDto> Helps);
public sealed record BargainIndexDto(List<BargainItemDto> Items, int TotalUser);
public sealed record BargainDetailDto(BargainItemDto ProductInfo, List<string> SliderImages, string Rule, string Description, BargainUserDto? UserBargain);
public sealed record BargainActionRequest(Guid BargainId, Guid? BargainUserId);
public sealed record BargainActionResultDto(Guid BargainUserId, decimal CutPrice, decimal RemainPrice, int Status);
public sealed record BargainRecordDto(Guid Id, Guid BargainId, string Title, string Image, decimal Price, decimal MinPrice, decimal CutPrice, int Status, DateTimeOffset CreatedAt);

public sealed record AdminBargainSaveRequest(
    Guid? Id, Guid ProductId, string Title, string? Info, string Image, string? Images,
    decimal Price, decimal MinPrice, decimal BargainMaxPrice, decimal BargainMinPrice, int BargainNum,
    int Stock, DateTimeOffset StartTime, DateTimeOffset StopTime, bool Status, int Sort, string? Rule, string? Description);
