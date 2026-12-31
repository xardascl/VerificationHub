using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VerificationHub.Api.Kyc;

public sealed class PassportSubmissionForm
{
    [Required] public string FirstName { get; set; } = null!;
    [Required] public string LastName { get; set; } = null!;
    public string? Patronymic { get; set; }
    [Required] public DateOnly DateOfBirth { get; set; }
    [Required] public string PassportSeries { get; set; } = null!;
    [Required] public string PassportNumber { get; set; } = null!;
    [Required] public DateOnly IssuedAt { get; set; }
    [Required] public string IssuedBy { get; set; } = null!;
    [Required] public string DivisionCode { get; set; } = null!;
    [Required] public IFormFile Document { get; set; } = null!;
}
