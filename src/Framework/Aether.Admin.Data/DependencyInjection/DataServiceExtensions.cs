using Aether.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Data.DependencyInjection;

public static class DataServiceExtensions
{
    public static IServiceCollection AddAetherData(
        this IServiceCollection services,
        string connectionString,
        IModel? compiledModel = null)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            if (compiledModel is not null)
            {
                options.UseModel(compiledModel);
            }
        });
        return services;
    }
}
