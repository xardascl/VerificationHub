using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Queries;

namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IVerificationCaseValidator
{
    Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request);
    Dictionary<string, string[]> ValidateList(Query query);
}
