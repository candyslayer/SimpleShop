namespace Aether.Modules.Member.Dtos;

// Auth
public sealed record ShopLoginRequest(string Account, string Password);
public sealed record ShopLoginMobileRequest(string Account, string Captcha, Guid? Spread);
public sealed record ShopLoginResponse(string Token, DateTimeOffset ExpiresTime, ShopUserProfileDto User);
public sealed record SendCodeResponse(string Phone, string MockCode);

// User Profile & Center
public sealed record ShopUserProfileDto(
    Guid Id,
    string Account,
    string Nickname,
    string Avatar,
    string Phone,
    string RealName,
    string Birthday,
    decimal NowMoney,
    decimal BrokeragePrice,
    int Integral,
    int Experience,
    int SignNum,
    int Level,
    bool IsPromoter,
    int PayCount,
    int SpreadCount,
    int Sex);

public sealed record UpdateShopUserRequest(string Nickname, string Avatar);
public sealed record BindPhoneRequest(string Account, string Captcha);
public sealed record ResetPasswordRequest(string Account, string Captcha, string Password);
public sealed record UserCenterMenuDto(string Name, string Url, string Pic);
public sealed record UserCenterMenuResponse(List<UserCenterMenuDto> RoutineSpreadBanner, List<UserCenterMenuDto> RoutineMyMenus);
public sealed record UserBalanceDto(decimal NowMoney, decimal Recharge, decimal OrderStatusSum, decimal BrokeragePrice);
public sealed record ShopUserLevelDto(Guid Id, string Name, int Experience, int Grade, int Discount, string Icon);
public sealed record IntegralRecordDto(Guid Id, string LinkId, string LinkType, int Type, string Title, int Integral, int Balance, string Mark, DateTimeOffset CreatedAt);
public sealed record ExperienceRecordDto(Guid Id, string LinkId, string LinkType, int Type, string Title, int Experience, int Balance, string Mark, DateTimeOffset CreatedAt);

// Address
public sealed record AddressCityDto(string Province, string City, int CityId, string District);
public sealed record SaveUserAddressRequest(
    Guid? Id,
    string RealName,
    string Phone,
    AddressCityDto Address,
    string Detail,
    bool IsDefault);
public sealed record IdRequest(Guid Id);
public sealed record UserAddressDto(
    Guid Id,
    string RealName,
    string Phone,
    string Province,
    string City,
    int CityId,
    string District,
    string Detail,
    int PostCode,
    string Longitude,
    string Latitude,
    bool IsDefault);
