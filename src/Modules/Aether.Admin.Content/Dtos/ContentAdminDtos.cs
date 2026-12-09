namespace Aether.Modules.Content.Dtos;

// Article
public sealed record AdminArticleRequest(Guid? Id, Guid CategoryId, string Title, string Author, string ImageInput, string Synopsis, string Content, int Sort, bool IsHot, bool IsBanner, bool Status);
public sealed record AdminArticleBindProductRequest(Guid Id, string ProductIds);

// City
public sealed record AdminCityDto(Guid Id, int CityId, int ParentId, int Level, string Name, string AreaCode, bool IsShow);
public sealed record AdminCityUpdateRequest(Guid Id, string Name, string AreaCode, bool IsShow);

// Customer Service
public sealed record AdminServiceStaffRequest(Guid? Id, Guid? UserId, string Nickname, string Avatar, bool Online, bool Status);
public sealed record AdminServiceLogDto(Guid Id, Guid FromUid, Guid ToUid, string Msn, int MsnType, DateTimeOffset CreatedAt);

// Attachment
public sealed record AdminAttachmentDto(Guid Id, string Name, string AttDir, string SattDir, long AttSize, string AttType, Guid? Pid, int ImageType, DateTimeOffset CreatedAt);
public sealed record AdminAttachmentSaveRequest(Guid? Id, string Name, string AttDir, string SattDir, long AttSize, string AttType, Guid? Pid, int ImageType);
public sealed record AdminAttachmentMoveRequest(Guid Pid, Guid[] AttrId);

// Store & Staff
public sealed record AdminStoreRequest(Guid? Id, string Name, string Introduction, string Phone, string Address, string DetailedAddress, string Image, string Latitude, string Longitude, string DayTime, bool IsShow);
public sealed record AdminStoreCountDto(int ShowCount, int HideCount, int DelCount);
public sealed record AdminStoreStaffDto(Guid Id, Guid UserId, Guid StoreId, string StaffName, string Phone, string Avatar, bool VerifyStatus, bool Status);
public sealed record AdminStoreStaffRequest(Guid? Id, Guid UserId, Guid StoreId, string StaffName, string Phone, string Avatar, bool VerifyStatus, bool Status);
public sealed record AdminStoreOrderDto(Guid Id, string OrderNo, Guid UserId, string RealName, string UserPhone, decimal PayPrice, string VerifyCode, DateTimeOffset CreatedAt);

// Express & Shipping Templates
public sealed record AdminExpressRequest(Guid? Id, string Code, string Name, int Sort, bool IsShow);
public sealed record AdminShippingRegionItem(int CityId, decimal First, decimal FirstPrice, decimal Renewal, decimal RenewalPrice, string Title);
public sealed record AdminShippingFreeItem(int CityId, int Number, decimal Price, string Title);
public sealed record AdminShippingTemplateDto(Guid Id, string Name, int Type, bool Appoint, int Sort);
public sealed record AdminShippingTemplateRequest(Guid? Id, string Name, int Type, bool Appoint, int Sort, List<AdminShippingRegionItem>? Regions = null, List<AdminShippingFreeItem>? Frees = null);
public sealed record AdminShippingRegionDto(Guid Id, Guid TempId, int CityId, decimal First, decimal FirstPrice, decimal Renewal, decimal RenewalPrice, int Type, string Title);
public sealed record AdminShippingFreeDto(Guid Id, Guid TempId, int CityId, int Number, decimal Price, int Type, string Title);
