using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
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
        var filter = NamePrefixSearch.Parse(search);
        if (!filter.CanMatch) return [];
        if (!filter.IsEmpty)
        {
            var pattern = filter.ToPostgresPattern();
            query = query.Where(x =>
                Regex.IsMatch(x.LastName + " " + x.FirstName + (x.Patronymic == null ? "" : " " + x.Patronymic),
                    pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline));
        }
        var ordered = ascending ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt);
        return await ordered.ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
    }
}
