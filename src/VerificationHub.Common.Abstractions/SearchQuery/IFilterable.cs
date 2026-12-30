namespace VerificationHub.Common.Abstractions.SearchQuery;

public interface IFilterable { IReadOnlyList<SearchQueryFilter> Filter { get; } }
