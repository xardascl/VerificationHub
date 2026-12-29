namespace VerificationHub.Api.Kyc;

public interface IVerificationCaseValidator
{
    Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request);
}
