using Aether.Common.DTOs;

namespace Aether.Modules.Product.Dtos;

// Home & Index
public sealed record HomeBannerItemDto(string Name, string Pic, string Url);
public sealed record HomeIndexResponse(
    List<HomeBannerItemDto> Banner,
    List<HomeBannerItemDto> Menus,
    List<string> Roll,
    List<ProductListItemDto> BastList,
    List<ProductListItemDto> FirstList,
    List<ProductListItemDto> Benefit,
    List<ProductListItemDto> LikeInfo);
public sealed record HomeGroomResponse(List<HomeBannerItemDto> Banner, Page<ProductListItemDto> List);
public sealed record ShareConfigResponse(string Title, string Synopsis, string Img);

// Category & Product
public sealed record CategoryTreeDto(Guid Id, Guid? ParentId, string Name, string Url, int Sort, List<CategoryTreeDto> Child);

public sealed record ProductListItemDto(
    Guid Id,
    string Image,
    string StoreName,
    string StoreInfo,
    decimal Price,
    decimal OtPrice,
    decimal VipPrice,
    int Sales,
    int Stock,
    string UnitName,
    bool IsHot,
    bool IsNew,
    bool IsBest,
    bool IsBenefit);

public sealed record ProductAttrDto(Guid Id, string AttrName, List<string> AttrValues);
public sealed record ProductAttrValueDto(
    Guid Id,
    string Suk,
    int Stock,
    int Sales,
    decimal Price,
    string Image,
    string Unique,
    decimal OtPrice);

public sealed record ProductDetailResponse(
    ProductInfoDto ProductInfo,
    List<ProductAttrDto> ProductAttr,
    Dictionary<string, ProductAttrValueDto> ProductValue,
    bool UserCollect,
    ProductReplySummaryDto ReplySummary);

public sealed record ProductInfoDto(
    Guid Id,
    string Image,
    string SliderImage,
    string StoreName,
    string StoreInfo,
    string Keyword,
    Guid CategoryId,
    decimal Price,
    decimal VipPrice,
    decimal OtPrice,
    decimal Postage,
    string UnitName,
    int Sales,
    int Stock,
    int Ficti,
    int Browse,
    bool IsPostage,
    int GiveIntegral,
    string VideoLink,
    int SpecType,
    string Description);

public sealed record ProductReplySummaryDto(int SumCount, int GoodCount, int InCount, int PoorCount, string ReplyChance);
public sealed record ProductReplyDto(
    Guid Id,
    int ProductScore,
    int ServiceScore,
    string Comment,
    string Pics,
    string? MerchantReplyContent,
    DateTimeOffset? MerchantReplyTime,
    string Nickname,
    string Avatar,
    string Sku,
    DateTimeOffset CreatedAt);

// Cart
public sealed record CartItemDto(
    Guid Id,
    Guid ProductId,
    string ProductAttrUnique,
    int CartNum,
    string StoreName,
    string Image,
    string Suk,
    decimal Price,
    decimal VipPrice,
    int Stock,
    bool IsValid);

public sealed record CartSaveResponse(Guid CartId);
public sealed record CartCountResponse(int Count);
public sealed record CartResetRequest(Guid Id, int Num, Guid ProductId, string Unique);

// Collect
public sealed record CollectRequest(Guid Id, string? Category);
public sealed record CollectBatchRequest(Guid[] Id, string? Category);
public sealed record ProductCollectDto(
    Guid Id,
    Guid ProductId,
    string StoreName,
    string Image,
    decimal Price,
    decimal OtPrice,
    int Sales,
    bool IsShow);
