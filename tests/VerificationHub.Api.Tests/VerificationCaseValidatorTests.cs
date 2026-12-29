using VerificationHub.Queries;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.BusinessLogic.Kyc;

namespace VerificationHub.Api.Tests;

public sealed class VerificationCaseValidatorTests
{
    private readonly VerificationCaseValidator _validator = new();

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(50)]
    [InlineData(100)]
    public void ValidateList_AllowedPageSizes_AreAccepted(int pageSize)
    {
        var errors = _validator.ValidateList(new ListVerificationCasesParameters(Page: int.MaxValue, PageSize: pageSize), out var request);
        Assert.Empty(errors);
        Assert.Equal(new QueryPaging(int.MaxValue, pageSize), request.Paging);
    }

    [Theory]
    [InlineData(0, 10, "page")]
    [InlineData(-1, 10, "page")]
    [InlineData(1, 11, "pageSize")]
    [InlineData(1, 0, "pageSize")]
    public void ValidateList_InvalidPaging_ReturnsFieldError(int page, int pageSize, string field)
    {
        var errors = _validator.ValidateList(new ListVerificationCasesParameters(Page: page, PageSize: pageSize), out _);
        Assert.Contains(field, errors.Keys);
    }

    [Fact]
    public void ValidateList_DefaultsAndInvalidFieldName()
    {
        Assert.Empty(_validator.ValidateList(new ListVerificationCasesParameters(), out var request));
        Assert.Equal(new QueryPaging(1, 10), request.Paging);
        Assert.Equal(new QuerySort("createdAt", SortDirection.Desc), request.Sort);
        Assert.Empty(request.Filters);
        var errors = _validator.ValidateList(new ListVerificationCasesParameters(FieldName: "unknown"), out _);
        Assert.Contains("fieldName", errors.Keys);
    }

    [Fact]
    public void ValidateList_CombinesSearchAndStatusFilters()
    {
        var errors = _validator.ValidateList(
            new ListVerificationCasesParameters(Search: " Ex Anna ", Status: "Draft"), out var request);
        Assert.Empty(errors);
        Assert.Contains(new QueryFilter("search", "Ex Anna"), request.Filters);
        Assert.Contains(new QueryFilter("status", "Draft"), request.Filters);
        Assert.Equal(2, request.Filters.Count);

        errors = _validator.ValidateList(new ListVerificationCasesParameters(Status: "unknown"), out _);
        Assert.Contains("status", errors.Keys);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("desc", false)]
    [InlineData("asc", true)]
    [InlineData(" ASC ", true)]
    [InlineData(" DeSc ", false)]
    public void ValidateSortDirection_ValidValues_ReturnExpectedDirection(string? value, bool expectedAscending)
    {
        var errors = _validator.ValidateList(new ListVerificationCasesParameters(SortDirection: value), out var request);
        Assert.Empty(errors);
        Assert.Equal(expectedAscending ? SortDirection.Asc : SortDirection.Desc, request.Sort?.SortDirection);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("invalid")]
    public void ValidateSortDirection_InvalidValues_ReturnErrors(string value)
    {
        var errors = _validator.ValidateList(new ListVerificationCasesParameters(SortDirection: value), out _);
        Assert.Contains("sortDirection", errors.Keys);
    }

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
