using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SkiaSharp;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.BusinessLogic.Kyc;

public sealed class PassportVerificationService(IPassportStore store, IImageTextRecognizer recognizer,
    IVerificationCaseValidator validator, IVerificationCaseRepository cases) : IPassportVerificationService
{
    public async Task<(PassportVerificationResult Result, bool Created)> CreateAsync(
        Guid key, PassportSubmission submission, CancellationToken token)
    {
        Validate(submission);
        if (key == Guid.Empty) throw new PassportValidationException(new() { ["Idempotency-Key"] = ["A non-empty UUID is required."] });
        var entity = new VerificationCase(submission.FirstName.Trim(), submission.LastName.Trim(),
            NormalizeOptional(submission.Patronymic), submission.DateOfBirth);
        entity.BeginDocumentCheck(entity.FirstName, entity.LastName, entity.Patronymic, entity.DateOfBirth);
        var document = MakeDocument(submission, entity.Id, key, Hash(submission));
        var saved = await store.CreateAsync(entity, document, token);
        if (saved.Document.CreationHash != document.CreationHash) throw new PassportConflictException();
        return (Result(saved), saved.Case.Id == entity.Id);
    }

    public async Task<PassportVerificationResult?> CorrectAsync(Guid id, PassportSubmission submission, CancellationToken token)
    {
        Validate(submission);
        var snapshot = await store.GetAsync(id, token);
        if (snapshot is null)
        {
            if (await cases.GetAsync(id, token) is not null) throw new PassportConflictException();
            return null;
        }
        if (snapshot.Case.Status != VerificationCaseStatus.NeedsCorrection) throw new PassportConflictException();
        var revision = snapshot.Document.Revision;
        snapshot.Case.BeginDocumentCheck(submission.FirstName.Trim(), submission.LastName.Trim(),
            NormalizeOptional(submission.Patronymic), submission.DateOfBirth);
        var doc = MakeDocument(submission, id, snapshot.Document.CreationKey, snapshot.Document.CreationHash);
        var updated = new PassportSnapshot(snapshot.Case, doc);
        if (!await store.SaveAsync(updated, revision, token)) throw new PassportConflictException();
        return Result(updated);
    }

    public async Task<PassportVerificationResult?> CheckAsync(Guid id, CancellationToken token)
    {
        var snapshot = await store.GetAsync(id, token);
        if (snapshot is null)
        {
            if (await cases.GetAsync(id, token) is not null) throw new PassportConflictException();
            return null;
        }
        if (snapshot.Case.Status is VerificationCaseStatus.DocumentVerified or VerificationCaseStatus.NeedsCorrection)
            return Result(snapshot);
        if (snapshot.Case.Status != VerificationCaseStatus.PendingDocumentCheck) throw new PassportConflictException();
        string text;
        try
        {
            using var image = new MemoryStream(snapshot.Document.Image, writable: false);
            text = await recognizer.RecognizeAsync(image, token);
        }
        catch (InvalidOperationException) { throw new PassportRecognitionException(); }
        var issues = PassportTextComparison.Compare(text, snapshot);
        snapshot.Document.Issues = string.Join(",", issues);
        snapshot.Case.CompleteDocumentCheck(issues.Count == 0);
        if (!await store.SaveAsync(snapshot, snapshot.Document.Revision, token)) throw new PassportConflictException();
        return Result(snapshot);
    }

    private void Validate(PassportSubmission s)
    {
        var errors = validator.Validate(new CreateVerificationCaseRequest(s.FirstName, s.LastName, s.Patronymic, s.DateOfBirth));
        if (!Regex.IsMatch(s.PassportSeries ?? "", @"\A[0-9]{4}\z")) errors["passportSeries"] = ["Use four digits."];
        if (!Regex.IsMatch(s.PassportNumber ?? "", @"\A[0-9]{6}\z")) errors["passportNumber"] = ["Use six digits."];
        if (!Regex.IsMatch(s.DivisionCode ?? "", @"\A[0-9]{3}-[0-9]{3}\z")) errors["divisionCode"] = ["Use 000-000."];
        if (s.IssuedAt < s.DateOfBirth || s.IssuedAt > DateOnly.FromDateTime(DateTime.UtcNow))
            errors["issuedAt"] = ["Issue date must be between birth date and today."];
        if (string.IsNullOrWhiteSpace(s.IssuedBy) || s.IssuedBy.Trim().Length > 300)
            errors["issuedBy"] = ["Issuing authority is required, at most 300 characters."];
        if (!ValidImage(s.Document))
            errors["document"] = ["Upload a valid single-frame JPEG or PNG, at most 10 MiB, 6000 pixels per side and 20 megapixels."];
        if (errors.Count > 0) throw new PassportValidationException(errors);
    }

    private static bool ValidImage(byte[] bytes)
    {
        if (bytes is null || bytes.Length == 0 || bytes.Length > 10 * 1024 * 1024) return false;
        try
        {
            if (IsAnimatedPng(bytes) || IsMultiPictureJpeg(bytes)) return false;
            using var stream = new SKMemoryStream(bytes);
            using var codec = SKCodec.Create(stream);
            if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
                return false;
            var info = codec.Info;
            if (info.Width < 1 || info.Height < 1 || info.Width > 6000 || info.Height > 6000 ||
                (long)info.Width * info.Height > 20_000_000 || codec.FrameCount > 1) return false;
            using var bitmap = new SKBitmap(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            return codec.GetPixels(bitmap.Info, bitmap.GetPixels()) == SKCodecResult.Success;
        }
        catch (Exception ex) when (ex is NotSupportedException or ArgumentException or InvalidOperationException)
        { return false; }
    }

    private static bool IsAnimatedPng(byte[] bytes)
    {
        if (bytes.Length < 8 || !bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return false;
        var offset = 8;
        while (offset <= bytes.Length - 12)
        {
            var length = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset, 4));
            if (length > bytes.Length - offset - 12) return true;
            if (bytes.AsSpan(offset + 4, 4).SequenceEqual("acTL"u8)) return true;
            offset += (int)length + 12;
        }
        return false;
    }

    private static bool IsMultiPictureJpeg(byte[] bytes)
    {
        if (bytes.Length < 4 || bytes[0] != 0xff || bytes[1] != 0xd8) return false;
        var offset = 2;
        while (offset + 3 < bytes.Length && bytes[offset] == 0xff)
        {
            while (offset < bytes.Length && bytes[offset] == 0xff) offset++;
            if (offset >= bytes.Length) return true;
            var marker = bytes[offset++];
            if (marker is 0xda or 0xd9) return false;
            if (marker is 0x01 or >= 0xd0 and <= 0xd7) continue;
            if (offset + 2 > bytes.Length) return true;
            var length = (bytes[offset] << 8) | bytes[offset + 1];
            if (length < 2 || length > bytes.Length - offset) return true;
            if (marker == 0xe2 && length >= 6 && bytes.AsSpan(offset + 2, 4).SequenceEqual("MPF\0"u8)) return true;
            offset += length;
        }
        return true;
    }

    private static PassportDocument MakeDocument(PassportSubmission s, Guid id, Guid key, string hash) => new()
    {
        CaseId = id, CreationKey = key, CreationHash = hash, PassportSeries = s.PassportSeries,
        PassportNumber = s.PassportNumber, IssuedAt = s.IssuedAt, IssuedBy = s.IssuedBy.Trim(),
        DivisionCode = s.DivisionCode, Image = s.Document, Revision = 1
    };

    private static string Hash(PassportSubmission s)
    {
        var metadata = JsonSerializer.SerializeToUtf8Bytes(s with { Document = [] });
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(metadata);
        hash.AppendData(s.Document);
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static PassportVerificationResult Result(PassportSnapshot s) =>
        new(s.Case.Id, s.Case.Status.ToString(), s.Document.Issues.Split(',', StringSplitOptions.RemoveEmptyEntries));

}
