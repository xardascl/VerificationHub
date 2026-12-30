using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Common.Abstractions.SearchQuery;

namespace VerificationHub.BusinessLogic.Abstractions.Interfaces;

public interface IVerificationCaseValidator
{
    Dictionary<string, string[]> Validate(CreateVerificationCaseRequest request);
    Dictionary<string, string[]> ValidateList(SearchQuery query);
}
