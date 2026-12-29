using System.Text.RegularExpressions;
using VerificationHub.Persistence.Abstractions;

namespace VerificationHub.Persistence;

internal sealed class NamePrefixSearch
{
    private readonly string[] words;

    private NamePrefixSearch(string[] words) => this.words = words;

    // Each of the three name columns holds at most NameMaxLength characters.
    // Every search word needs at least one distinct character in those columns.
    private const int MaxNameCharacters = 3 * VerificationCaseLimits.NameMaxLength;
    public bool CanMatch => words.Length <= MaxNameCharacters &&
        words.Sum(word => (long)word.Length) <= MaxNameCharacters &&
        !words.Any(word => word.Contains('\0'));
    public bool IsEmpty => words.Length == 0;

    public static NamePrefixSearch Parse(string? search) =>
        new((search ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public bool Matches(string? lastName, string? firstName, string? patronymic)
    {
        var index = 0;
        foreach (var word in string.Join(" ", lastName, firstName, patronymic)
                     .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (index < words.Length && word.StartsWith(words[index], StringComparison.OrdinalIgnoreCase))
                index++;
        }
        return index == words.Length;
    }

    // Regex.Escape escapes metacharacters for literal matching in PostgreSQL ARE.
    // Singleline allows the separator to skip words across line breaks.
    public string ToPostgresPattern()
    {
        const string separator = ".*[[:space:]]+";
        return "(^|[[:space:]])" + string.Join(separator, words.Select(Regex.Escape));
    }
}
