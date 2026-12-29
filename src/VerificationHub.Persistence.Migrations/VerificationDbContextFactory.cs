using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VerificationHub.Persistence;

namespace VerificationHub.Persistence.Migrations;

public sealed class VerificationDbContextFactory : IDesignTimeDbContextFactory<VerificationDbContext>
{
    public VerificationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VerificationHub")
            ?? throw new InvalidOperationException("ConnectionStrings__VerificationHub is required.");
        var options = new DbContextOptionsBuilder<VerificationDbContext>()
            .UseNpgsql(connectionString, postgres =>
                postgres.MigrationsAssembly(typeof(MigrationsAssembly).Assembly.FullName))
            .Options;
        return new VerificationDbContext(options);
    }
}
