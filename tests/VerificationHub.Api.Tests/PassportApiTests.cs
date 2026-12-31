using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using VerificationHub.Api.Kyc;
using VerificationHub.BusinessLogic.Abstractions.Interfaces;
using VerificationHub.BusinessLogic.Abstractions.Models;
using VerificationHub.BusinessLogic.Kyc;
using VerificationHub.Persistence;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Api.Tests;

public sealed class PassportApiTests : IAsyncLifetime
{
    internal const string RecognizedText = """
        ТЕСТОВЫЕ ДАННЫЕ
        ФАМИЛИЯ СОКОЛОВ
        ИМЯ ИВАН
        ОТЧЕСТВО ПЕТРОВИЧ
        ДАТА РОЖДЕНИЯ 12.04.1995
        СЕРИЯ 1234
        НОМЕР 567890
        ДАТА ВЫДАЧИ 10.02.2020
        КЕМ ВЫДАН ОТДЕЛ ТЕСТОВОГО РАЙОНА
        КОД ПОДРАЗДЕЛЕНИЯ 123-456
        """;

    private readonly TestRecognizer recognizer = new();
    private WebApplication app = null!;
    private HttpClient client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddScoped<IVerificationCaseService, VerificationCaseService>();
        builder.Services.AddScoped<IVerificationCaseValidator, VerificationCaseValidator>();
        builder.Services.AddScoped<IPassportVerificationService, PassportVerificationService>();
        builder.Services.AddSingleton<IImageTextRecognizer>(recognizer);
        builder.Services.AddSingleton<InMemoryVerificationCaseRepository>();
        builder.Services.AddSingleton<IVerificationCaseRepository>(sp => sp.GetRequiredService<InMemoryVerificationCaseRepository>());
        builder.Services.AddSingleton<IPassportStore, InMemoryPassportStore>();
        app = builder.Build();
        VerificationCaseEndpoints.Map(app);
        await app.StartAsync();
        client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    }

    public async Task DisposeAsync()
    {
        client.Dispose();
        await app.DisposeAsync();
    }

    private sealed class TestRecognizer : IImageTextRecognizer
    {
        public string Text { get; set; } = RecognizedText;
        public bool Fail { get; set; }
        public Task<string> RecognizeAsync(Stream image, CancellationToken cancellationToken) =>
            Fail ? Task.FromException<string>(new InvalidOperationException("Synthetic OCR failure")) : Task.FromResult(Text);
    }

    internal static MultipartFormDataContent Submission(string firstName = "Иван", byte[]? image = null,
        string contentType = "image/png", string? omit = null, string? issuedAt = null)
    {
        var form = new MultipartFormDataContent();
        var fields = new Dictionary<string, string>
        {
            ["firstName"] = firstName, ["lastName"] = "Соколов", ["patronymic"] = "Петрович",
            ["dateOfBirth"] = "1995-04-12", ["passportSeries"] = "1234", ["passportNumber"] = "567890",
            ["issuedAt"] = issuedAt ?? "2020-02-10", ["issuedBy"] = "Отдел тестового района", ["divisionCode"] = "123-456"
        };
        foreach (var (name, value) in fields)
            if (name != omit) form.Add(new StringContent(value), name);
        if (omit != "document")
        {
            var bytes = image ?? File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "synthetic-ocr.png"));
            var file = new ByteArrayContent(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "document", "synthetic.png");
        }
        return form;
    }

    private async Task<HttpResponseMessage> CreateAsync(Guid key, MultipartFormDataContent form)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/verification-cases/passport") { Content = form };
        request.Headers.Add("Idempotency-Key", key.ToString());
        return await client.SendAsync(request);
    }

    private static async Task<PassportVerificationResult> ResultAsync(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode,
            $"Expected a successful passport response, got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        var result = await response.Content.ReadFromJsonAsync<PassportVerificationResult>();
        Assert.NotNull(result);
        return result;
    }

    [Fact]
    public async Task CreateCheckReplayAndCorrect_KeepSameCaseAndHideDocument()
    {
        var key = Guid.NewGuid();
        using var created = await CreateAsync(key, Submission());
        Assert.True(created.StatusCode == HttpStatusCode.Created,
            $"Expected 201, got {(int)created.StatusCode}: {await created.Content.ReadAsStringAsync()}");
        var pending = await ResultAsync(created);
        Assert.Equal("PendingDocumentCheck", pending.Status);

        using var replay = await CreateAsync(key, Submission());
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(pending.Id, (await ResultAsync(replay)).Id);
        using var conflict = await CreateAsync(key, Submission(firstName: "Пётр"));
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        using var check = await client.PostAsync($"/verification-cases/{pending.Id}/document-check", null);
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        var verified = await ResultAsync(check);
        Assert.Equal("DocumentVerified", verified.Status);
        Assert.Empty(verified.Issues);
        using var repeat = await client.PostAsync($"/verification-cases/{pending.Id}/document-check", null);
        Assert.Equal(HttpStatusCode.OK, repeat.StatusCode);
        Assert.Equal(verified.Id, (await ResultAsync(repeat)).Id);

        var detail = await client.GetStringAsync($"/verification-cases/{pending.Id}");
        using var search = await client.PostAsJsonAsync("/verification-cases/search", new { });
        var list = await search.Content.ReadAsStringAsync();
        using var filtered = await client.PostAsJsonAsync("/verification-cases/search", new
        {
            filter = new[] { new { fieldName = "status", value = "DocumentVerified" }, new { fieldName = "search", value = "Сок Иван" } }
        });
        filtered.EnsureSuccessStatusCode();
        var matches = await filtered.Content.ReadFromJsonAsync<VerificationHub.Common.Abstractions.SearchQuery.PagedResult<VerificationCaseResponse>>();
        Assert.Equal(1, matches!.TotalCount);
        Assert.Equal(pending.Id, Assert.Single(matches.Items).Id);
        foreach (var json in new[] { detail, list })
        foreach (var secret in new[] { "passportSeries", "passportNumber", "divisionCode", "issuedBy", "documentBytes", "document" })
            Assert.DoesNotContain($"{(char)34}{secret}{(char)34}", json, StringComparison.OrdinalIgnoreCase);
        using var correction = await client.PutAsync($"/verification-cases/{pending.Id}/passport", Submission());
        Assert.Equal(HttpStatusCode.Conflict, correction.StatusCode);
    }

    [Theory]
    [InlineData("ИМЯ ИВАН", "ИМЯ ПЁТР", "NameMismatch")]
    [InlineData("ФАМИЛИЯ СОКОЛОВ", "ФАМИЛИЯ СОКОЛОВА", "NameMismatch")]
    [InlineData("ОТЧЕСТВО ПЕТРОВИЧ", "ОТЧЕСТВО ИВАНОВИЧ", "NameMismatch")]
    [InlineData("ДАТА РОЖДЕНИЯ 12.04.1995", "ДАТА РОЖДЕНИЯ 10.02.2020", "BirthDateMismatch")]
    [InlineData("ДАТА ВЫДАЧИ 10.02.2020", "ДАТА ВЫДАЧИ 12.04.1995", "PassportMismatch")]
    [InlineData("СЕРИЯ 1234", "СЕРИЯ 12345", "PassportMismatch")]
    [InlineData("НОМЕР 567890", "НОМЕР 567891", "PassportMismatch")]
    [InlineData("КЕМ ВЫДАН ОТДЕЛ ТЕСТОВОГО РАЙОНА", "КЕМ ВЫДАН ДРУГОЙ ОТДЕЛ", "PassportMismatch")]
    [InlineData("КОД ПОДРАЗДЕЛЕНИЯ 123-456", "КОД ПОДРАЗДЕЛЕНИЯ 123-457", "PassportMismatch")]
    public async Task Check_ReportsExactFieldMismatches(string original, string replacement, string issue)
    {
        recognizer.Text = RecognizedText.Replace(original, replacement);
        using var created = await CreateAsync(Guid.NewGuid(), Submission());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await ResultAsync(created)).Id;
        using var check = await client.PostAsync($"/verification-cases/{id}/document-check", null);
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        var result = await ResultAsync(check);
        Assert.Equal("NeedsCorrection", result.Status);
        Assert.Contains(issue, result.Issues);
    }

    [Fact]
    public async Task UnreadableAndCorrection_ReuseId_ThenVerify()
    {
        recognizer.Text = "";
        using var created = await CreateAsync(Guid.NewGuid(), Submission());
        var id = (await ResultAsync(created)).Id;
        using var check = await client.PostAsync($"/verification-cases/{id}/document-check", null);
        var failed = await ResultAsync(check);
        Assert.Equal("NeedsCorrection", failed.Status);
        Assert.Contains("DocumentUnreadable", failed.Issues);
        using var corrected = await client.PutAsync($"/verification-cases/{id}/passport", Submission(firstName: "Пётр"));
        Assert.Equal(HttpStatusCode.OK, corrected.StatusCode);
        Assert.Equal(id, (await ResultAsync(corrected)).Id);
        recognizer.Text = RecognizedText.Replace("ИМЯ ИВАН", "ИМЯ ПЁТР");
        using var retry = await client.PostAsync($"/verification-cases/{id}/document-check", null);
        Assert.Equal("DocumentVerified", (await ResultAsync(retry)).Status);
        var detail = await client.GetFromJsonAsync<VerificationCaseResponse>($"/verification-cases/{id}");
        Assert.Equal("Пётр", detail!.FirstName);
        using var search = await client.PostAsJsonAsync("/verification-cases/search", new { });
        var page = await search.Content.ReadFromJsonAsync<VerificationHub.Common.Abstractions.SearchQuery.PagedResult<VerificationCaseResponse>>();
        Assert.Equal(1, page!.TotalCount);
    }

    [Fact]
    public async Task SwappedNamesAndDates_DoNotMatch()
    {
        recognizer.Text = RecognizedText
            .Replace("ФАМИЛИЯ СОКОЛОВ", "ФАМИЛИЯ ИВАН")
            .Replace("ИМЯ ИВАН", "ИМЯ СОКОЛОВ")
            .Replace("ДАТА РОЖДЕНИЯ 12.04.1995", "ДАТА РОЖДЕНИЯ 10.02.2020")
            .Replace("ДАТА ВЫДАЧИ 10.02.2020", "ДАТА ВЫДАЧИ 12.04.1995");
        using var created = await CreateAsync(Guid.NewGuid(), Submission());
        var id = (await ResultAsync(created)).Id;
        using var check = await client.PostAsync($"/verification-cases/{id}/document-check", null);
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        var result = await ResultAsync(check);
        Assert.Equal("NeedsCorrection", result.Status);
        Assert.Contains("NameMismatch", result.Issues);
        Assert.Contains("BirthDateMismatch", result.Issues);
        Assert.Contains("PassportMismatch", result.Issues);
    }

    [Fact]
    public async Task RecognitionFailure_LeavesPendingAndCanRetry()
    {
        recognizer.Fail = true;
        using var created = await CreateAsync(Guid.NewGuid(), Submission());
        var id = (await ResultAsync(created)).Id;
        using var failed = await client.PostAsync($"/verification-cases/{id}/document-check", null);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        var detail = await client.GetFromJsonAsync<VerificationCaseResponse>($"/verification-cases/{id}");
        Assert.Equal("PendingDocumentCheck", detail!.Status);
        recognizer.Fail = false;
        using var retry = await client.PostAsync($"/verification-cases/{id}/document-check", null);
        Assert.Equal("DocumentVerified", (await ResultAsync(retry)).Status);
    }

    [Theory]
    [InlineData("firstName")]
    [InlineData("lastName")]
    [InlineData("dateOfBirth")]
    [InlineData("passportSeries")]
    [InlineData("passportNumber")]
    [InlineData("issuedAt")]
    [InlineData("issuedBy")]
    [InlineData("divisionCode")]
    [InlineData("document")]
    public async Task MissingRequiredField_ReturnsBadRequest(string field)
    {
        using var response = await CreateAsync(Guid.NewGuid(), Submission(omit: field));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidKeyFormatImageSizeAndDates_AreRejected()
    {
        using var noKey = await client.PostAsync("/verification-cases/passport", Submission());
        Assert.Equal(HttpStatusCode.BadRequest, noKey.StatusCode);
        using var badKey = new HttpRequestMessage(HttpMethod.Post, "/verification-cases/passport") { Content = Submission() };
        badKey.Headers.Add("Idempotency-Key", "not-a-uuid");
        using var badKeyResponse = await client.SendAsync(badKey);
        Assert.Equal(HttpStatusCode.BadRequest, badKeyResponse.StatusCode);
        using var badType = await CreateAsync(Guid.NewGuid(), Submission(contentType: "text/plain"));
        Assert.Equal(HttpStatusCode.BadRequest, badType.StatusCode);
        using var badImage = await CreateAsync(Guid.NewGuid(), Submission(image: [1, 2, 3]));
        Assert.Equal(HttpStatusCode.BadRequest, badImage.StatusCode);
        using var tooLarge = await CreateAsync(Guid.NewGuid(), Submission(image: new byte[10 * 1024 * 1024 + 1]));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, tooLarge.StatusCode);
        using var date = await CreateAsync(Guid.NewGuid(), Submission(issuedAt: "1990-01-01"));
        Assert.Equal(HttpStatusCode.BadRequest, date.StatusCode);
    }

    [Fact]
    public async Task MultiFrameMarkersAndExcessiveWidth_AreRejected()
    {
        static byte[] Encode(int width, int height, SKEncodedImageFormat format)
        {
            using var bitmap = new SKBitmap(width, height);
            bitmap.Erase(SKColors.White);
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(format, 95);
            return data.ToArray();
        }

        static uint Crc32(ReadOnlySpan<byte> bytes)
        {
            uint crc = 0xffffffff;
            foreach (var b in bytes)
            {
                crc ^= b;
                for (var i = 0; i < 8; i++)
                    crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0u);
            }
            return ~crc;
        }

        var png = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "synthetic-ocr.png"));
        // Insert an acTL chunk after IHDR, with a valid CRC.
        byte[] chunk = [0, 0, 0, 8, 97, 99, 84, 76, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(chunk.AsSpan(16), Crc32(chunk.AsSpan(4, 12)));
        var animatedPng = png[..33].Concat(chunk).Concat(png[33..]).ToArray();

        var jpeg = Encode(16, 16, SKEncodedImageFormat.Jpeg);
        using var validJpeg = await CreateAsync(Guid.NewGuid(), Submission(image: jpeg, contentType: "image/jpeg"));
        Assert.Equal(HttpStatusCode.Created, validJpeg.StatusCode);
        // APP2 MPF marker, followed by a TIFF header.
        byte[] mpf = [0xff, 0xe2, 0, 14, 77, 80, 70, 0, 73, 73, 42, 0, 8, 0, 0, 0];
        var multiPictureJpeg = jpeg[..2].Concat(mpf).Concat(jpeg[2..]).ToArray();
        using var animated = await CreateAsync(Guid.NewGuid(), Submission(image: animatedPng));
        using var multiPicture = await CreateAsync(Guid.NewGuid(), Submission(image: multiPictureJpeg, contentType: "image/jpeg"));
        using var wide = await CreateAsync(Guid.NewGuid(), Submission(image: Encode(6001, 1, SKEncodedImageFormat.Png)));
        Assert.Equal(HttpStatusCode.BadRequest, animated.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, multiPicture.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, wide.StatusCode);
    }

    [Fact]
    public async Task DraftAndUnknownId_CannotBeChecked()
    {
        using var draft = await client.PostAsJsonAsync("/verification-cases",
            new { firstName = "Anna", lastName = "Example", dateOfBirth = "1995-04-12" });
        var id = (await draft.Content.ReadFromJsonAsync<CreatedVerificationCase>())!.Id;
        using var conflict = await client.PostAsync($"/verification-cases/{id}/document-check", null);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var missing = await client.PostAsync($"/verification-cases/{Guid.NewGuid()}/document-check", null);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var update = await client.PutAsync($"/verification-cases/{Guid.NewGuid()}/passport", Submission());
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        var detail = await client.GetFromJsonAsync<VerificationCaseResponse>($"/verification-cases/{id}");
        Assert.Equal("Draft", detail!.Status);
    }
}
