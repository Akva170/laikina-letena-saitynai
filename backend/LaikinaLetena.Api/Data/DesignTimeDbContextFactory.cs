using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LaikinaLetena.Api.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ShelterDbContext>
{
    public ShelterDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<ShelterDbContext>()
            .UseNpgsql("Host=localhost;Database=laikina_letena;Username=laikina_letena_app")
            .Options);
}
