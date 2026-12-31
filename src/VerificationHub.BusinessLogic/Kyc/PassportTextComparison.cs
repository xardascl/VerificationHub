using System.Globalization;
using System.Text.RegularExpressions;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.BusinessLogic.Kyc;

internal static class PassportTextComparison
{
    private static readonly string[] Labels =
    [
        "ДАТА РОЖДЕНИЯ", "ДАТА ВЫДАЧИ", "КОД ПОДРАЗДЕЛЕНИЯ", "ПАСПОРТ ВЫДАН",
        "КЕМ ВЫДАН", "ФАМИЛИЯ", "ИМЯ", "ОТЧЕСТВО", "СЕРИЯ", "НОМЕР"
    ];

    public static List<string> Compare(string text, PassportSnapshot snapshot)
    {
        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return ["DocumentUnreadable"];

        var normalized = text.ToUpperInvariant().Replace('Ё', 'Е');
        // Separate labels that OCR placed on the same line.
        foreach (var label in Labels)
            normalized = Regex.Replace(normalized, @"(?<=\S)[ \t]+(?=" + label + @"(?:\s|:|$))", "\n");
        var fields = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        string? current = null;
        foreach (var raw in normalized.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var label = Labels.FirstOrDefault(x => raw == x || raw.StartsWith(x + " ", StringComparison.Ordinal) ||
                raw.StartsWith(x + ":", StringComparison.Ordinal));
            if (label is not null)
            {
                current = label;
                if (!fields.TryAdd(label, [])) fields[label].Add("!DUPLICATE!");
                var value = raw[label.Length..].TrimStart(' ', ':').Trim();
                if (value.Length > 0) fields[label].Add(value);
            }
            else if (current is not null)
            {
                fields[current].Add(raw);
            }
        }

        string? Read(params string[] labels)
        {
            var found = labels.Where(fields.ContainsKey).ToArray();
            if (found.Length != 1) return null;
            var value = string.Join(" ", fields[found[0]]);
            return value.Length > 0 && !value.Contains("!DUPLICATE!", StringComparison.Ordinal) ? Normalize(value) : null;
        }

        var c = snapshot.Case;
        var d = snapshot.Document;
        var patronymic = Read("ОТЧЕСТВО");
        if (Read("ФАМИЛИЯ") != Normalize(c.LastName) || Read("ИМЯ") != Normalize(c.FirstName) ||
            (fields.ContainsKey("ОТЧЕСТВО") && patronymic is null) ||
            (patronymic ?? "") != Normalize(c.Patronymic)) issues.Add("NameMismatch");
        if (!MatchesDate(Read("ДАТА РОЖДЕНИЯ"), c.DateOfBirth)) issues.Add("BirthDateMismatch");

        var series = Read("СЕРИЯ");
        var number = Read("НОМЕР");
        var compactSeries = CompactDigits(series);
        if (number is null && compactSeries is { Length: 10 })
        {
            number = compactSeries[4..];
            compactSeries = compactSeries[..4];
        }
        if (compactSeries != d.PassportSeries || CompactDigits(number) != d.PassportNumber ||
            !MatchesDate(Read("ДАТА ВЫДАЧИ"), d.IssuedAt) ||
            Read("КЕМ ВЫДАН", "ПАСПОРТ ВЫДАН") != Normalize(d.IssuedBy) ||
            Read("КОД ПОДРАЗДЕЛЕНИЯ")?.Replace(" ", "") != d.DivisionCode) issues.Add("PassportMismatch");
        return issues;
    }

    private static string Normalize(string? value) =>
        Regex.Replace(value?.Trim().ToUpperInvariant().Replace('Ё', 'Е') ?? "", @"\s+", " ");

    private static string? CompactDigits(string? value)
    {
        if (value is null || !Regex.IsMatch(value, @"\A[0-9\s]+\z")) return null;
        return Regex.Replace(value, @"\s+", "");
    }

    private static bool MatchesDate(string? value, DateOnly expected) =>
        DateOnly.TryParseExact(value, ["dd.MM.yyyy", "dd/MM/yyyy", "dd-MM-yyyy"], CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var actual) && actual == expected;
}
