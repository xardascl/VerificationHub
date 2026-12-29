namespace VerificationHub.BusinessLogic.Kyc;

public interface IVerificationCaseValidator
{
    Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request);
    Dictionary<string, string[]> ValidateSortDirection(string? sortDirection, out bool ascending);
}
