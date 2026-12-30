namespace VerificationHub.Queries;

public interface IFilterable { IReadOnlyList<QueryFilter> Filter { get; } }
