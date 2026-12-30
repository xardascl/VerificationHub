using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Persistence.Abstractions;
using VerificationHub.Common.Abstractions.SearchQuery;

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

    public async Task<PagedResult<VerificationCaseResponse>> ListAsync(SearchQuery query,
        CancellationToken cancellationToken)
    {
        var effectiveQuery = query.Sort.Count == 0
            ? query with { Sort = [new SearchQuerySort("createdAt", SearchQuerySortDirection.Desc)] }
            : query;
        var page = await repository.ListAsync(effectiveQuery, cancellationToken);
        return new PagedResult<VerificationCaseResponse>(page.Items.Select(Map).ToArray(), page.TotalCount, page.Page, page.PageSize);
    }

    private static VerificationCaseResponse Map(VerificationCase entity) =>
        new(entity.Id, entity.FirstName, entity.LastName, entity.Patronymic, entity.DateOfBirth,
            entity.Status.ToString(), entity.CreatedAt);
}
