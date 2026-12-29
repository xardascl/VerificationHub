using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Persistence.Abstractions;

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

    public async Task<IReadOnlyList<VerificationCaseResponse>> ListAsync(ListVerificationCasesRequest request,
        CancellationToken cancellationToken) =>
        (await repository.ListAsync(new VerificationCaseQuery(request.Search, request.Ascending),
            cancellationToken)).Select(Map).ToArray();

    private static VerificationCaseResponse Map(VerificationCase entity) =>
        new(entity.Id, entity.FirstName, entity.LastName, entity.Patronymic, entity.DateOfBirth,
            entity.Status.ToString(), entity.CreatedAt);
}
