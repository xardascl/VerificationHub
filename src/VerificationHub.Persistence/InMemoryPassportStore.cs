using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Persistence;

public sealed class InMemoryPassportStore(InMemoryVerificationCaseRepository cases) : IPassportStore
{
    private readonly Dictionary<Guid, PassportSnapshot> documents = new();
    private readonly object gate = new();

    public Task<PassportSnapshot> CreateAsync(VerificationCase entity, PassportDocument document, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            var existing = documents.Values.FirstOrDefault(x => x.Document.CreationKey == document.CreationKey);
            if (existing is not null) return Task.FromResult(Copy(existing));
            cases.Replace(entity);
            var snapshot = new PassportSnapshot(entity, document);
            documents.Add(entity.Id, Copy(snapshot));
            return Task.FromResult(Copy(snapshot));
        }
    }

    public Task<PassportSnapshot?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate) return Task.FromResult(documents.TryGetValue(id, out var item) ? Copy(item) : null);
    }

    public Task<bool> SaveAsync(PassportSnapshot snapshot, long expectedRevision, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (!documents.TryGetValue(snapshot.Case.Id, out var current) || current.Document.Revision != expectedRevision)
                return Task.FromResult(false);
            snapshot.Document.Revision = expectedRevision + 1;
            documents[snapshot.Case.Id] = Copy(snapshot);
            cases.Replace(snapshot.Case);
            return Task.FromResult(true);
        }
    }

    private static PassportSnapshot Copy(PassportSnapshot value) => new(value.Case.Copy(), new PassportDocument
    {
        CaseId = value.Document.CaseId, CreationKey = value.Document.CreationKey, CreationHash = value.Document.CreationHash,
        PassportSeries = value.Document.PassportSeries, PassportNumber = value.Document.PassportNumber,
        IssuedAt = value.Document.IssuedAt, IssuedBy = value.Document.IssuedBy, DivisionCode = value.Document.DivisionCode,
        Image = value.Document.Image.ToArray(), Issues = value.Document.Issues, Revision = value.Document.Revision
    });
}
