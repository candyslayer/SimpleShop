namespace Aether.Modules.Content.Dtos;

// Article
public sealed record ArticleCategoryDto(Guid Id, string Name, int Sort);
public sealed record ArticleListItemDto(Guid Id, Guid CategoryId, string Title, string Author, string ImageInput, string Synopsis, int Visit, DateTimeOffset CreatedAt);
public sealed record ArticleDetailDto(Guid Id, Guid CategoryId, string Title, string Author, string ImageInput, string Synopsis, string Content, int Visit, DateTimeOffset CreatedAt);

// City
public sealed record CityTreeDto(int CityId, int ParentId, string Name, List<CityTreeDto> Child);

// Store Pickup
public sealed record StorePickupDto(Guid Id, string Name, string Introduction, string Phone, string Address, string DetailedAddress, string Image, string Latitude, string Longitude, string DayTime, bool IsShow = true);

// Logistics
public sealed record ExpressCompanyDto(Guid Id, string Code, string Name, int Sort = 0, bool IsShow = true);

// Upload
public sealed record FileResultDto(string FileName, string ExtName, long FileSize, string Url, string Type);

// QrCode
public sealed record QrCodeGetRequest(string? Path, string? Scene, int Width = 280);
public sealed record QrCodeResultDto(string Code);

// Customer Service
public sealed record ServiceStaffDto(Guid Id, Guid? UserId, string Nickname, string Avatar, bool Online);
public sealed record ServiceMessageDto(Guid Id, Guid FromUid, Guid ToUid, string Msn, int MsnType, DateTimeOffset CreatedAt);

// WeChat
public sealed record WechatProgramLoginRequest(string NickName, string Avatar, int Sex, string? Country, string? Province, string? City, Guid? SpreadSpid);
public sealed record WechatAuthorizeUrlResponse(string Url);
public sealed record WechatJsConfigResponse(string AppId, long Timestamp, string NonceStr, string Signature, string[] JsApiList);
public sealed record WechatLogoResponse(string LogoUrl);
public sealed record WechatInfoDto(Guid Id, string Name, string AppId);
