using VerificationHub.Api.Kyc;

namespace VerificationHub.Api.Tests;

public sealed class VerificationCaseValidatorTests
{
    private readonly VerificationCaseValidator _validator = new();

    [Fact]
    public void Validate_ValidRequest_ReturnsNoErrors()
    {
        var request = new CreateVerificationCaseRequest("Anna", "Example", null, new DateOnly(1995, 4, 12));

        Assert.Empty(_validator.Validate(request));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Validate_RequiredNamesMissing_ReturnsErrors(string? value)
    {
        var request = new CreateVerificationCaseRequest(value, value, null, new DateOnly(1995, 4, 12));

        var errors = _validator.Validate(request);

        Assert.Contains("firstName", errors.Keys);
        Assert.Contains("lastName", errors.Keys);
        Assert.DoesNotContain("patronymic", errors.Keys);
    }

    [Theory]
    [InlineData(100, false)]
    [InlineData(101, true)]
    public void Validate_NameLength_EnforcesLimitAfterTrimming(int length, bool invalid)
    {
        var name = " " + new string('A', length) + " ";
        var request = new CreateVerificationCaseRequest(name, name, name, new DateOnly(1995, 4, 12));

        var errors = _validator.Validate(request);

        Assert.Equal(invalid, errors.ContainsKey("firstName"));
        Assert.Equal(invalid, errors.ContainsKey("lastName"));
        Assert.Equal(invalid, errors.ContainsKey("patronymic"));
    }

    [Fact]
    public void Validate_MissingDefaultOrFutureDate_ReturnsError()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        foreach (var date in new DateOnly?[] { null, default(DateOnly), today.AddDays(1) })
        {
            var request = new CreateVerificationCaseRequest("Anna", "Example", null, date);
            Assert.Contains("dateOfBirth", _validator.Validate(request).Keys);
        }
    }

    [Fact]
    public void Validate_TodaysDate_IsAccepted()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var request = new CreateVerificationCaseRequest("Anna", "Example", "  ", today);

        Assert.Empty(_validator.Validate(request));
    }
}
