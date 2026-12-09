using Aether.Data.Context;
using Aether.Modules.Inventory.Configurations;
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
            new InventoryEntityConfigurationContributor()
        ]);
    }
}
