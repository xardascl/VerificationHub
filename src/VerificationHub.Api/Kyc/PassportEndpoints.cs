using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;

namespace VerificationHub.Api.Kyc;

public static class PassportEndpoints
{
    private const long RequestLimit = 12 * 1024 * 1024;
    private const long ImageLimit = 10 * 1024 * 1024;

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/passport", CreateAsync).Accepts<PassportSubmissionForm>("multipart/form-data")
            .Produces<PassportVerificationResult>(201).Produces<PassportVerificationResult>(200)
            .ProducesValidationProblem().Produces(409).Produces(413);
        group.MapPut("/{id:guid}/passport", CorrectAsync).Accepts<PassportSubmissionForm>("multipart/form-data")
            .Produces<PassportVerificationResult>().ProducesValidationProblem().Produces(404).Produces(409).Produces(413);
        group.MapPost("/{id:guid}/document-check", CheckAsync)
            .Produces<PassportVerificationResult>().Produces(404).Produces(409).Produces(503);
    }

    private static async Task<IResult> CreateAsync(HttpRequest request, [FromServices] IPassportVerificationService service,
        [FromHeader(Name = "Idempotency-Key")] Guid idempotencyKey, CancellationToken token)
    {
        if (idempotencyKey == Guid.Empty)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Idempotency-Key"] = ["A UUID is required."] });
        return await SubmitAsync(request, async submission =>
        {
            var (result, created) = await service.CreateAsync(idempotencyKey, submission, token);
            return created ? Results.Created($"/verification-cases/{result.Id}", result) : Results.Ok(result);
        }, token);
    }

    private static Task<IResult> CorrectAsync(Guid id, HttpRequest request, [FromServices] IPassportVerificationService service, CancellationToken token) =>
        SubmitAsync(request, async submission =>
        {
            var result = await service.CorrectAsync(id, submission, token);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }, token);

    private static async Task<IResult> CheckAsync(Guid id, [FromServices] IPassportVerificationService service, CancellationToken token)
    {
        try
        {
            var result = await service.CheckAsync(id, token);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }
        catch (PassportConflictException) { return Results.Conflict(); }
        catch (PassportRecognitionException) { return Results.StatusCode(503); }
    }

    private static async Task<IResult> SubmitAsync(HttpRequest request, Func<PassportSubmission, Task<IResult>> submit,
        CancellationToken token)
    {
        if (request.ContentLength > RequestLimit) return Results.StatusCode(413);
        if (!request.HasFormContentType) return Results.BadRequest();
        try
        {
            var form = await request.ReadFormAsync(token);
            var file = form.Files.GetFile("document");
            if (file is null || form.Files.Count != 1) return Results.BadRequest();
            if (file.Length > ImageLimit) return Results.StatusCode(413);
            if (file.ContentType is not ("image/jpeg" or "image/png")) return Results.BadRequest();
            if (!DateOnly.TryParseExact(form["dateOfBirth"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var birth) ||
                !DateOnly.TryParseExact(form["issuedAt"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var issued)) return Results.BadRequest();
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, token);
            var bytes = buffer.ToArray();
            if (file.ContentType == "image/jpeg" && !bytes.AsSpan().StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ||
                file.ContentType == "image/png" && !bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                return Results.BadRequest();
            var submission = new PassportSubmission(form["firstName"].ToString(), form["lastName"].ToString(),
                form["patronymic"].ToString(), birth, form["passportSeries"].ToString(),
                form["passportNumber"].ToString(), issued, form["issuedBy"].ToString(),
                form["divisionCode"].ToString(), bytes);
            return await submit(submission);
        }
        catch (PassportValidationException ex) { return Results.ValidationProblem(ex.Errors); }
        catch (PassportConflictException) { return Results.Conflict(); }
        catch (InvalidDataException) { return Results.BadRequest(); }
        catch (BadHttpRequestException ex) when (ex.StatusCode == 413) { return Results.StatusCode(413); }
    }
}
