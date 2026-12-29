using VerificationHub.Kyc;

namespace VerificationHub.BusinessLogic.Kyc;

public sealed class VerificationCaseService(IVerificationCaseRepository repository) : IVerificationCaseService
{
    public async Task<Guid> CreateAsync(CreateVerificationCaseRequest request,
        CancellationToken cancellationToken)
    {
        var entity = new VerificationCase(request.FirstName!.Trim(), request.LastName!.Trim(),
            string.IsNullOrWhiteSpace(request.Patronymic) ? null : request.Patronymic.Trim(),
            request.DateOfBirth!.Value);

        await repository.CreateAsync(entity, cancellationToken);
        return entity.Id;
    }

    public async Task<VerificationCaseResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAsync(id, cancellationToken);
        return entity is null ? null : Map(entity);
    }

    public async Task<IReadOnlyList<VerificationCaseResponse>> ListAsync(string? search, bool ascending,
        CancellationToken cancellationToken) =>
        (await repository.ListAsync(search, ascending, cancellationToken)).Select(Map).ToArray();

    private static VerificationCaseResponse Map(VerificationCase entity) =>
        new(entity.Id, entity.FirstName, entity.LastName, entity.Patronymic, entity.DateOfBirth,
            entity.Status.ToString(), entity.CreatedAt);
}
