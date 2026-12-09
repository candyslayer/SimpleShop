namespace Aether.Modules.Platform.Dtos;

// Config, Form, Group, GroupData, Notice
public sealed record ConfigSaveFormRequest(Guid? FormId, Dictionary<string, string> Fields);
public sealed record ConfigInfoDto(Guid Id, string Name, string Title, string Value, bool Status);
public sealed record FormTempDto(Guid Id, string Name, string Info, string Content);
public sealed record FormTempRequest(Guid? Id, string Name, string Info, string Content);
public sealed record GroupDto(Guid Id, string Name, string Info, Guid? FormId);
public sealed record GroupRequest(Guid? Id, string Name, string Info, Guid? FormId);
public sealed record GroupDataDto(Guid Id, Guid Gid, string Value, int Sort, bool Status);
public sealed record GroupDataRequest(Guid? Id, Guid Gid, string Value, int Sort, bool Status);
public sealed record NotificationDto(Guid Id, string Mark, string Title, string Content, int Type, bool Status);
public sealed record NotificationRequest(Guid? Id, string Mark, string Title, string Content, int Type, bool Status);

// Captcha & Login Pic
public sealed record ValidateCodeDto(string Key, string Code);
public sealed record AdminLoginPicDto(string BackgroundImage, string LoginLogo, string Logo);

// WeChat & SMS unified DTOs
public sealed record WechatRecordDto(Guid Id, string Category, string KeyName, string Title, string Content, bool Status, DateTimeOffset CreatedAt);
public sealed record WechatRecordRequest(Guid? Id, string? KeyName, string? Title, string? Content, bool Status = true);
public sealed record WechatTagBatchRequest(Guid TagId, string[] OpenIds);
public sealed record SmsRecordDto(Guid Id, string Phone, string Content, string TemplateId, int ResultCode, string Memo, DateTimeOffset CreatedAt);
public sealed record SmsLoginInfoDto(bool IsLogin, string Account, int SmsCount);
public sealed record SmsPayPackageDto(Guid Id, string Title, int Num, decimal Price);
public sealed record PaymentCallbackRequest(string OrderNo, string? TransactionId, decimal Amount);
