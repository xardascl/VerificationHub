using Microsoft.EntityFrameworkCore;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Persistence;

public sealed class PostgresPassportStore(VerificationDbContext db) : IPassportStore
{
    public async Task<PassportSnapshot> CreateAsync(VerificationCase entity, PassportDocument document,
        CancellationToken cancellationToken)
    {
        var existing = await db.PassportDocuments.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CreationKey == document.CreationKey, cancellationToken);
        if (existing is not null)
            return new(await db.VerificationCases.AsNoTracking().SingleAsync(x => x.Id == existing.CaseId, cancellationToken), existing);
        db.VerificationCases.Add(entity);
        db.PassportDocuments.Add(document);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            existing = await db.PassportDocuments.AsNoTracking()
                .SingleOrDefaultAsync(x => x.CreationKey == document.CreationKey, cancellationToken);
            if (existing is null) throw;
            return new(await db.VerificationCases.AsNoTracking().SingleAsync(x => x.Id == existing.CaseId, cancellationToken), existing);
        }
        return new(entity, document);
    }

    public async Task<PassportSnapshot?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var document = await db.PassportDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.CaseId == id, cancellationToken);
        if (document is null) return null;
        var entity = await db.VerificationCases.AsNoTracking().SingleAsync(x => x.Id == id, cancellationToken);
        return new(entity, document);
    }

    public async Task<bool> SaveAsync(PassportSnapshot snapshot, long expectedRevision, CancellationToken cancellationToken)
    {
        var document = await db.PassportDocuments.SingleOrDefaultAsync(x => x.CaseId == snapshot.Case.Id, cancellationToken);
        if (document is null || document.Revision != expectedRevision) return false;
        var entity = await db.VerificationCases.SingleAsync(x => x.Id == snapshot.Case.Id, cancellationToken);
        db.Entry(entity).CurrentValues.SetValues(snapshot.Case);
        db.Entry(document).CurrentValues.SetValues(snapshot.Document);
        document.Revision = expectedRevision + 1;
        try { await db.SaveChangesAsync(cancellationToken); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
}
