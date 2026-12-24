using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace VerificationHub.Api.Kyc;

public interface IVerificationCaseRepository
{
    Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken);
    Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken);
}

public sealed class VerificationDbContext(DbContextOptions<VerificationDbContext> options) : DbContext(options)
{
    public DbSet<VerificationCase> VerificationCases => Set<VerificationCase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<VerificationCase>();
        entity.ToTable("VerificationCases");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Id).ValueGeneratedNever();
        entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Patronymic).HasMaxLength(100);
        entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
    }
}

internal sealed class PostgresVerificationCaseRepository(VerificationDbContext db) : IVerificationCaseRepository
{
    public async Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken)
    {
        db.VerificationCases.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.VerificationCases.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
}

internal sealed class InMemoryVerificationCaseRepository : IVerificationCaseRepository
{
    private readonly ConcurrentDictionary<Guid, VerificationCase> cases = new();

    public Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!cases.TryAdd(entity.Id, entity))
            throw new InvalidOperationException("Duplicate verification case ID.");
        return Task.CompletedTask;
    }

    public Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(cases.GetValueOrDefault(id));
    }
}
