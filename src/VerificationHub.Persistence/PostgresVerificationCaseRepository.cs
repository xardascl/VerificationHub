using Microsoft.EntityFrameworkCore;
using VerificationHub.Kyc;

namespace VerificationHub.Persistence;

public sealed class PostgresVerificationCaseRepository(VerificationDbContext db) : IVerificationCaseRepository
{
    public async Task CreateAsync(VerificationCase entity, CancellationToken cancellationToken)
    {
        db.VerificationCases.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<VerificationCase?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.VerificationCases.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
}
