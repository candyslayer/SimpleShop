using System.Diagnostics.CodeAnalysis;
using Aether.Data.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Aether.Data.Context;

[UnconditionalSuppressMessage("AOT", "IL2026:RequiresUnreferencedCode", Justification = "Uses compiled model or pre-configured contributors")]
[UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "Uses compiled model or pre-configured contributors")]
public class AppDbContext(
    DbContextOptions<AppDbContext> options,
    IEnumerable<IEntityConfigurationContributor>? contributors = null) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        if (contributors is not null)
        {
            foreach (var contributor in contributors)
            {
                contributor.Configure(b);
            }
        }
    }
}
