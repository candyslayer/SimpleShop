using Aether.Data.Entities;

namespace Aether.Modules.Platform.Entities;

public sealed class ShopConfig : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public Guid? FormId { get; set; }
    public string Value { get; set; } = string.Empty;
    public bool Status { get; set; } = true;
}

public sealed class ShopFormTemp : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public string Content { get; set; } = "{}";
}

public sealed class ShopGroup : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public Guid? FormId { get; set; }
}

public sealed class ShopGroupData : TenantEntity
{
    public Guid Gid { get; set; }
    public string Value { get; set; } = "{}";
    public int Sort { get; set; }
    public bool Status { get; set; } = true;
}

public sealed class ShopNotification : TenantEntity
{
    public string Mark { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int Type { get; set; } = 1;
    public bool Status { get; set; } = true;
}

public sealed class ShopWechatRecord : TenantEntity
{
    public string Category { get; set; } = string.Empty; // template, reply, qrcode, routine_qrcode, routine_token, routine_form, user_tag, user_log
    public string KeyName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = "{}";
    public bool Status { get; set; } = true;
}

public sealed class ShopSmsRecord : TenantEntity
{
    public string Phone { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string TemplateId { get; set; } = string.Empty;
    public int ResultCode { get; set; } = 100;
    public string Memo { get; set; } = "Mock发送成功";
}
