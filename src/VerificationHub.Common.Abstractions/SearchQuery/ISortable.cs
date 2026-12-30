namespace VerificationHub.Common.Abstractions.SearchQuery;

public interface ISortable { IReadOnlyList<SearchQuerySort> Sort { get; } }
