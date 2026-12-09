using Aether.Data.Context;
using Aether.Modules.Content.Configurations;
using Aether.Modules.Inventory.Configurations;
using Aether.Modules.Marketing.Configurations;
using Aether.Modules.Member.Configurations;
using Aether.Modules.Order.Configurations;
using Aether.Modules.Platform.Configurations;
using Aether.Modules.Product.Configurations;
using Aether.System.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Aether.Host;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var database = Environment.GetEnvironmentVariable("AETHER_DATABASE") ?? "Host=localhost;Database=aether_admin;Port=5432;Username=postgres;Password=CHANGE_ME";
        optionsBuilder.UseNpgsql(database);
        return new AppDbContext(optionsBuilder.Options, [
            new SystemEntityConfigurationContributor(),
            new InventoryEntityConfigurationContributor(),
            new MemberEntityConfigurationContributor(),
            new ProductEntityConfigurationContributor(),
            new MarketingEntityConfigurationContributor(),
            new OrderEntityConfigurationContributor(),
            new ContentEntityConfigurationContributor(),
            new PlatformEntityConfigurationContributor()
        ]);
    }
}
