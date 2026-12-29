using VerificationHub.BusinessLogic.Abstractions.Models;

namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IVerificationCaseValidator
{
    Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request);
    Dictionary<string, string[]> ValidateList(ListVerificationCasesParameters parameters, out ListVerificationCasesRequest request);
}
