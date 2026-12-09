using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.Member.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Member.Configurations;

public sealed class ShopUserConfiguration : IEntityTypeConfiguration<ShopUser>
{
    public void Configure(EntityTypeBuilder<ShopUser> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user");
        b.Property(x => x.Account).HasColumnName("account").HasMaxLength(64);
        b.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(256);
        b.Property(x => x.SecurityStamp).HasColumnName("security_stamp");
        b.Property(x => x.RealName).HasColumnName("real_name").HasMaxLength(64);
        b.Property(x => x.Birthday).HasColumnName("birthday").HasMaxLength(32);
        b.Property(x => x.CardId).HasColumnName("card_id").HasMaxLength(32);
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(255);
        b.Property(x => x.GroupId).HasColumnName("group_id").HasMaxLength(255);
        b.Property(x => x.TagId).HasColumnName("tag_id").HasMaxLength(255);
        b.Property(x => x.Nickname).HasColumnName("nickname").HasMaxLength(128);
        b.Property(x => x.Avatar).HasColumnName("avatar").HasMaxLength(512);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
        b.Property(x => x.AddIp).HasColumnName("add_ip").HasMaxLength(64);
        b.Property(x => x.LastIp).HasColumnName("last_ip").HasMaxLength(64);
        b.Property(x => x.NowMoney).HasColumnName("now_money").HasPrecision(18, 2);
        b.Property(x => x.BrokeragePrice).HasColumnName("brokerage_price").HasPrecision(18, 2);
        b.Property(x => x.Integral).HasColumnName("integral");
        b.Property(x => x.Experience).HasColumnName("experience");
        b.Property(x => x.SignNum).HasColumnName("sign_num");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.Level).HasColumnName("level");
        b.Property(x => x.SpreadUid).HasColumnName("spread_uid");
        b.Property(x => x.SpreadTime).HasColumnName("spread_time");
        b.Property(x => x.UserType).HasColumnName("user_type").HasMaxLength(32);
        b.Property(x => x.IsPromoter).HasColumnName("is_promoter");
        b.Property(x => x.PayCount).HasColumnName("pay_count");
        b.Property(x => x.SpreadCount).HasColumnName("spread_count");
        b.Property(x => x.Addres).HasColumnName("addres").HasMaxLength(255);
        b.Property(x => x.LoginType).HasColumnName("login_type").HasMaxLength(32);
        b.Property(x => x.LastLoginTime).HasColumnName("last_login_time");
        b.Property(x => x.Sex).HasColumnName("sex");
        b.Property(x => x.Country).HasColumnName("country").HasMaxLength(32);
        b.Property(x => x.IsLogoff).HasColumnName("is_logoff");
        b.HasIndex(x => new { x.TenantId, x.Account }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Phone });
    }
}

public sealed class ShopUserAddressConfiguration : IEntityTypeConfiguration<ShopUserAddress>
{
    public void Configure(EntityTypeBuilder<ShopUserAddress> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_address");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.RealName).HasColumnName("real_name").HasMaxLength(64);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
        b.Property(x => x.Province).HasColumnName("province").HasMaxLength(64);
        b.Property(x => x.City).HasColumnName("city").HasMaxLength(64);
        b.Property(x => x.CityId).HasColumnName("city_id");
        b.Property(x => x.District).HasColumnName("district").HasMaxLength(64);
        b.Property(x => x.Detail).HasColumnName("detail").HasMaxLength(256);
        b.Property(x => x.PostCode).HasColumnName("post_code");
        b.Property(x => x.Longitude).HasColumnName("longitude").HasMaxLength(32);
        b.Property(x => x.Latitude).HasColumnName("latitude").HasMaxLength(32);
        b.Property(x => x.IsDefault).HasColumnName("is_default");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.IsDel });
    }
}

public sealed class ShopUserLevelConfiguration : IEntityTypeConfiguration<ShopUserLevel>
{
    public void Configure(EntityTypeBuilder<ShopUserLevel> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_user_level");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.Experience).HasColumnName("experience");
        b.Property(x => x.IsShow).HasColumnName("is_show");
        b.Property(x => x.Grade).HasColumnName("grade");
        b.Property(x => x.Discount).HasColumnName("discount");
        b.Property(x => x.Icon).HasColumnName("icon").HasMaxLength(512);
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.Grade });
    }
}

public sealed class ShopUserIntegralRecordConfiguration : IEntityTypeConfiguration<ShopUserIntegralRecord>
{
    public void Configure(EntityTypeBuilder<ShopUserIntegralRecord> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_integral_record");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.LinkId).HasColumnName("link_id").HasMaxLength(64);
        b.Property(x => x.LinkType).HasColumnName("link_type").HasMaxLength(32);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Integral).HasColumnName("integral");
        b.Property(x => x.Balance).HasColumnName("balance");
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(255);
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.CreatedAt });
    }
}

public sealed class ShopUserExperienceRecordConfiguration : IEntityTypeConfiguration<ShopUserExperienceRecord>
{
    public void Configure(EntityTypeBuilder<ShopUserExperienceRecord> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_experience_record");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.LinkId).HasColumnName("link_id").HasMaxLength(64);
        b.Property(x => x.LinkType).HasColumnName("link_type").HasMaxLength(32);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Experience).HasColumnName("experience");
        b.Property(x => x.Balance).HasColumnName("balance");
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(255);
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.CreatedAt });
    }
}

public sealed class ShopUserBillConfiguration : IEntityTypeConfiguration<ShopUserBill>
{
    public void Configure(EntityTypeBuilder<ShopUserBill> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_bill");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.LinkId).HasColumnName("link_id").HasMaxLength(64);
        b.Property(x => x.Pm).HasColumnName("pm");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Category).HasColumnName("category").HasMaxLength(64);
        b.Property(x => x.Type).HasColumnName("type").HasMaxLength(64);
        b.Property(x => x.Number).HasColumnName("number").HasPrecision(18, 2);
        b.Property(x => x.Balance).HasColumnName("balance").HasPrecision(18, 2);
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(255);
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.Category, x.CreatedAt });
    }
}

public sealed class MemberEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new ShopUserConfiguration());
        b.ApplyConfiguration(new ShopUserAddressConfiguration());
        b.ApplyConfiguration(new ShopUserLevelConfiguration());
        b.ApplyConfiguration(new ShopUserIntegralRecordConfiguration());
        b.ApplyConfiguration(new ShopUserExperienceRecordConfiguration());
        b.ApplyConfiguration(new ShopUserBillConfiguration());
        b.ApplyConfiguration(new ShopUserSignConfiguration());
        b.ApplyConfiguration(new ShopUserRechargeConfiguration());
        b.ApplyConfiguration(new ShopUserExtractConfiguration());
        b.ApplyConfiguration(new ShopUserBrokerageRecordConfiguration());
        b.ApplyConfiguration(new ShopUserGroupConfiguration());
        b.ApplyConfiguration(new ShopUserTagConfiguration());
        b.ApplyConfiguration(new ShopUserTaskConfiguration());
    }
}
