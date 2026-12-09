namespace Aether.Modules.Member.Dtos;

// Sign
public sealed record SignConfigItemDto(int Day, int Integral);
public sealed record SignSummaryDto(int SumSignDay, bool IsDaySign, bool IsYesterdaySign, int SignNum, int Integral);
public sealed record SignResultDto(int Integral, int SignNum, string Title);
public sealed record SignRecordDto(Guid Id, string Title, int Number, int Balance, DateOnly SignDate, DateTimeOffset CreatedAt);
public sealed record SignMonthDto(string Month, List<SignRecordDto> List);
public sealed record UserSignInfoRequest(bool All, bool Integral, bool Sign);

// Recharge
public sealed record RechargePackageDto(Guid Id, decimal Price, decimal GiveMoney);
public sealed record RechargeIndexResponse(List<RechargePackageDto> RechargeQuota, string[] RechargeAttention);
public sealed record UserRechargeRequest(decimal Price, string? From, string? PayType, Guid? RecharId);
public sealed record UserRechargeResponse(string OrderId, decimal Price, decimal GivePrice, bool Paid, string Message);

// Brokerage / Spread / Extract
public sealed record CommissionSummaryDto(decimal LastDayCount, decimal ExtractCount, decimal CommissionCount);
public sealed record RankUserDto(Guid Uid, string Nickname, string Avatar, int Count, decimal BrokeragePrice);
public sealed record RankNumberResponse(int Position);
public sealed record ExtractBankConfigResponse(string[] ExtractBank, decimal MinPrice, decimal BrokenCommission);
public sealed record ExtractCashRequest(string ExtractType, decimal Money, string? Name, string? Bankname, string? Cardum, string? AlipayCode, string? Wechat);
public sealed record BrokerageRecordDto(Guid Id, string Title, int Type, decimal Price, decimal Balance, string Mark, DateTimeOffset CreatedAt);
public sealed record SpreadCountResponse(decimal Count);
public sealed record SpreadPeopleDto(Guid Uid, string Nickname, string Avatar, DateTimeOffset CreatedAt, int ChildCount, int OrderCount, decimal NumberCount);
public sealed record SpreadOrderItemDto(string OrderId, string Nickname, string Avatar, decimal Number, DateTimeOffset Time);
public sealed record SpreadBannerDto(Guid Id, string Title, string Pic);
