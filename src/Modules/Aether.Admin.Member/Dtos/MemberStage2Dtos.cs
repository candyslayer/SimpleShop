namespace Aether.Modules.Member.Dtos;

// Finance
public sealed record AdminRechargeLogDto(Guid Id, Guid UserId, string OrderId, decimal Price, decimal GivePrice, string RechargeType, bool Paid, DateTimeOffset? PayTime, DateTimeOffset CreatedAt);
public sealed record AdminBalanceStatsDto(decimal Total, decimal Today, decimal Month);
public sealed record AdminExtractApplyDto(Guid Id, Guid UserId, string RealName, string ExtractType, string BankCode, string BankName, string AlipayCode, string Wechat, decimal ExtractPrice, decimal Balance, int Status, string Mark, DateTimeOffset CreatedAt);
public sealed record AdminExtractUpdateRequest(Guid Id, int Status, string? FailMsg);

// Retail / Spread
public sealed record AdminRetailStatisticsDto(int SpreadUserCount, int OrderCount, decimal TotalBrokerage, decimal ExtractBrokerage);
public sealed record AdminRetailConfigDto(bool BrokerageFuncStatus, int StoreBrokerageRatio, int StoreBrokerageTwo, int BrokerageBindind, decimal UserExtractMinPrice);
public sealed record AdminRetailUserQueryRequest(Guid UserId, int Type, string? Keywords, int Page = 1, int Size = 20);
public sealed record AdminRetailOrderDto(Guid Id, string LinkId, string Title, decimal Price, decimal Balance, DateTimeOffset CreatedAt);

// System User Level & Task
public sealed record AdminSystemUserLevelRequest(Guid? Id, string Name, int Experience, bool IsShow, int Grade, int Discount, string Icon);
public sealed record AdminSystemUserLevelDetailDto(Guid Id, string Name, int Experience, bool IsShow, int Grade, int Discount, string Icon);
public sealed record AdminUserTaskDto(Guid Id, int LevelId, string Name, string TaskType, int Number, int Experience, bool IsShow, bool IsMust, int Sort, string Illustrate);
public sealed record AdminUserTaskRequest(Guid? Id, int LevelId, string Name, string TaskType, int Number, int Experience, bool IsShow, bool IsMust, int Sort, string Illustrate);
