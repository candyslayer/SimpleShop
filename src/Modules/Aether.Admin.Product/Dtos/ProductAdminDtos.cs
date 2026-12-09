namespace Aether.Modules.Product.Dtos;

// Admin Category
public sealed record AdminCategoryDto(Guid Id, Guid? ParentId, string Name, int Type, string Url, string Extra, bool Status, int Sort);

// Admin Product
public sealed record AdminProductHeaderDto(string Name, int Count, int Type);
public sealed record AdminProductListItemDto(
    Guid Id, string Image, string StoreName, Guid CategoryId, decimal Price, decimal Cost, decimal OtPrice,
    int Stock, int Sales, int Ficti, int Sort, bool IsShow, bool IsHot, bool IsNew, bool IsBest, bool IsBenefit, DateTimeOffset CreatedAt);

public sealed record AdminProductAttrInput(string AttrName, string AttrValues);
public sealed record AdminProductAttrValueInput(string Suk, int Stock, decimal Price, decimal Cost, decimal OtPrice, string Image, string BarCode, decimal Weight, decimal Volume);

public sealed record AdminProductSaveRequest(
    Guid? Id,
    string Image,
    string SliderImage,
    string StoreName,
    string StoreInfo,
    string Keyword,
    string BarCode,
    Guid CategoryId,
    decimal Price,
    decimal VipPrice,
    decimal OtPrice,
    decimal Cost,
    decimal Postage,
    string UnitName,
    int Sort,
    int Stock,
    bool IsShow,
    bool IsHot,
    bool IsBenefit,
    bool IsBest,
    bool IsNew,
    bool IsPostage,
    int GiveIntegral,
    bool IsGood,
    int Ficti,
    string VideoLink,
    int SpecType,
    string Description,
    List<AdminProductAttrInput>? Attr,
    List<AdminProductAttrValueInput>? AttrValue);

public sealed record AdminProductDetailDto(
    Guid Id,
    string Image,
    string SliderImage,
    string StoreName,
    string StoreInfo,
    string Keyword,
    string BarCode,
    Guid CategoryId,
    decimal Price,
    decimal VipPrice,
    decimal OtPrice,
    decimal Cost,
    decimal Postage,
    string UnitName,
    int Sort,
    int Stock,
    bool IsShow,
    bool IsHot,
    bool IsBenefit,
    bool IsBest,
    bool IsNew,
    bool IsPostage,
    int GiveIntegral,
    bool IsGood,
    int Ficti,
    string VideoLink,
    int SpecType,
    string Description,
    List<AdminProductAttrInput> Attr,
    List<ProductAttrValueDto> AttrValue);

// Admin Rule
public sealed record AdminProductRuleDto(Guid Id, string RuleName, string RuleValue);
public sealed record AdminProductRuleRequest(Guid? Id, string RuleName, string RuleValue);

// Admin Reply
public sealed record AdminProductReplySaveRequest(Guid? Id, Guid ProductId, int ProductScore, int ServiceScore, string Comment, string? Pics, string? Nickname, string? Avatar, string? Sku);
public sealed record AdminProductReplyCommentRequest(Guid Id, string MerchantReplyContent);
