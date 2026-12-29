namespace VerificationHub.Queries;

public interface IFilterable { IReadOnlyList<QueryFilter> Filters { get; } }
