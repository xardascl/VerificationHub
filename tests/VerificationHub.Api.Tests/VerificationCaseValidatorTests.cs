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
        Assert.Empty(_validator.ValidateList(new Query([], [], new QueryPaging(int.MaxValue, pageSize))));
    }

    [Theory]
    [InlineData(0, 10, "page")]
    [InlineData(-1, 10, "page")]
    [InlineData(1, 11, "pageSize")]
    [InlineData(1, 0, "pageSize")]
    public void ValidateList_InvalidPaging_ReturnsFieldError(int page, int pageSize, string field)
    {
        Assert.Contains(field, _validator.ValidateList(new Query([], [], new QueryPaging(page, pageSize))).Keys);
    }

    [Fact]
    public void ValidateList_ValidatesEverySortAndFilter_WithoutChangingQuery()
    {
        var sorts = new QuerySort[] { new("createdAt", SortDirection.Desc) };
        var filters = new QueryFilter[] { new("search", "Ex Anna"), new("status", "Draft") };
        var query = new Query(sorts, filters, new QueryPaging(1, 10));
        Assert.Empty(_validator.ValidateList(query));
        Assert.Same(sorts, query.Sort);
        Assert.Same(filters, query.Filter);
        Assert.Equal(new QuerySort("createdAt", SortDirection.Desc), Assert.Single(query.Sort));
        Assert.Equal(2, query.Filter.Count);
        Assert.Empty(_validator.ValidateList(new Query([], [], new QueryPaging(1, 10))));
    }

    [Fact]
    public void ValidateList_InvalidAndDuplicateFields_ReturnErrors()
    {
        var query = new Query(
            [new("createdAt", SortDirection.Asc), new("createdAt", SortDirection.Desc), new("unknown", (SortDirection)99)],
            [new("search", "Anna"), new("search", "Boris"), new("unknown", "x"), new("status", "invalid")],
            new QueryPaging(0, 11));
        var errors = _validator.ValidateList(query);
        foreach (var field in new[] { "fieldName", "sortDirection", "filter", "status", "page", "pageSize" })
            Assert.Contains(field, errors.Keys);
    }

    [Fact]
    public void ValidateList_RejectsEachInvalidFieldIndependently()
    {
        var paging = new QueryPaging(1, 10);
        var cases = new (Query Query, string Error)[]
        {
            (new Query([new("unknown", SortDirection.Asc)], [], paging), "fieldName"),
            (new Query([new("createdAt", SortDirection.Asc), new("createdAt", SortDirection.Desc)], [], paging), "fieldName"),
            (new Query([new("createdAt", (SortDirection)99)], [], paging), "sortDirection"),
            (new Query([], [new("unknown", "value")], paging), "filter"),
            (new Query([], [new("search", "Anna"), new("search", "Boris")], paging), "filter"),
            (new Query([], [new("status", "unknown")], paging), "status")
        };
        foreach (var (query, error) in cases)
            Assert.Contains(error, _validator.ValidateList(query).Keys);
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
