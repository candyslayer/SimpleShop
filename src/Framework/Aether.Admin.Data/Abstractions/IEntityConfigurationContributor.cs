using Microsoft.EntityFrameworkCore;

namespace Aether.Data.Abstractions;

public interface IEntityConfigurationContributor
{
    void Configure(ModelBuilder modelBuilder);
}
