using Microsoft.EntityFrameworkCore;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Persistence;

public sealed class VerificationDbContext(DbContextOptions<VerificationDbContext> options) : DbContext(options)
{
    public DbSet<VerificationCase> VerificationCases => Set<VerificationCase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<VerificationCase>();
        entity.ToTable("VerificationCases");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.FirstName).HasMaxLength(VerificationCaseLimits.NameMaxLength).IsRequired();
        entity.Property(x => x.LastName).HasMaxLength(VerificationCaseLimits.NameMaxLength).IsRequired();
        entity.Property(x => x.Patronymic).HasMaxLength(VerificationCaseLimits.NameMaxLength);
        entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
    }
}
