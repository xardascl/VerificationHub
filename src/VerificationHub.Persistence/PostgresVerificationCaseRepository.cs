using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VerificationHub.Persistence.Abstractions;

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

    public async Task<IReadOnlyList<VerificationCase>> ListAsync(
        VerificationCaseQuery query, CancellationToken cancellationToken)
    {
        var matches = db.VerificationCases.AsNoTracking();
        var filter = NamePrefixSearch.Parse(query.Search);
        if (!filter.CanMatch) return [];
        if (!filter.IsEmpty)
        {
            var pattern = filter.ToPostgresPattern();
            matches = matches.Where(x =>
                Regex.IsMatch(x.LastName + " " + x.FirstName + (x.Patronymic == null ? "" : " " + x.Patronymic),
                    pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline));
        }
        var ordered = query.Ascending ? matches.OrderBy(x => x.CreatedAt) : matches.OrderByDescending(x => x.CreatedAt);
        return await ordered.ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
    }
}
