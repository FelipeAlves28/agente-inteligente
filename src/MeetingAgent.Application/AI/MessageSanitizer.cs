using System.Text.RegularExpressions;

namespace MeetingAgent.Application.AI;

public static partial class MessageSanitizer
{
    public static string RemovePlaceholders(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return string.Empty;

        var withoutPlaceholders = PlaceholderPattern().Replace(content, " ");
        var withoutSpaceBeforePunctuation = SpaceBeforePunctuationPattern().Replace(withoutPlaceholders, "$1");
        var collapsedSpaces = RepeatedSpacePattern().Replace(withoutSpaceBeforePunctuation, " ");

        var lines = collapsedSpaces
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);

        var joined = string.Join('\n', lines).Trim();
        return DanglingSignOffPattern().Replace(joined, string.Empty).Trim();
    }

    [GeneratedRegex(@"(\[(?![^\]\n]*://)[^\]\n]*\](?!\())|(\{[^}\n]*\})")]
    private static partial Regex PlaceholderPattern();

    [GeneratedRegex(@"\s+([,.;:!?])")]
    private static partial Regex SpaceBeforePunctuationPattern();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex RepeatedSpacePattern();

    [GeneratedRegex(@"[,;:]\s*$")]
    private static partial Regex DanglingSignOffPattern();
}
