using System.Globalization;
using System.Text;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Identifica a escolha do cliente entre os horários propostos (RF07), aceitando
/// ordinais ("o segundo"), índices ("opção 2", "3") e o dia do mês.
/// </summary>
public sealed class RescheduleChoiceInterpreter : IRescheduleChoiceInterpreter
{
    private static readonly (string Term, int Index)[] Ordinals =
    {
        ("primeir", 0),
        ("segund", 1),
        ("terceir", 2)
    };

    public DateTime? Interpret(string clientMessage, IReadOnlyList<DateTime> proposedSlots)
    {
        if (proposedSlots.Count == 0 || string.IsNullOrWhiteSpace(clientMessage))
            return null;

        var normalized = Normalize(clientMessage);

        foreach (var (term, index) in Ordinals)
        {
            if (normalized.Contains(term, StringComparison.Ordinal) && index < proposedSlots.Count)
                return proposedSlots[index];
        }

        var numbers = ExtractNumbers(normalized);

        foreach (var number in numbers)
        {
            if (number >= 1 && number <= proposedSlots.Count)
                return proposedSlots[number - 1];
        }

        foreach (var number in numbers)
        {
            var match = proposedSlots.FirstOrDefault(slot => slot.Day == number);
            if (match != default)
                return match;
        }

        return null;
    }

    private static IReadOnlyList<int> ExtractNumbers(string normalizedText)
    {
        var numbers = new List<int>();

        foreach (var token in normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var digits = new string(token.Where(char.IsDigit).ToArray());
            if (digits.Length > 0 && int.TryParse(digits, out var value))
                numbers.Add(value);
        }

        return numbers;
    }

    private static string Normalize(string text)
    {
        var lowered = text.ToLowerInvariant();
        var decomposed = lowered.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
