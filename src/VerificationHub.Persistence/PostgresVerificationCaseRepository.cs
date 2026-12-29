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

    public async Task<IReadOnlyList<VerificationCase>> ListAsync(string? search, bool ascending, CancellationToken cancellationToken)
    {
        var query = db.VerificationCases.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                (x.LastName + " " + x.FirstName + (x.Patronymic == null ? "" : " " + x.Patronymic)).ToLower().Contains(term) ||
                (x.FirstName + " " + x.LastName + (x.Patronymic == null ? "" : " " + x.Patronymic)).ToLower().Contains(term));
        }
        var ordered = ascending ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt);
        return await ordered.ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
    }
}
