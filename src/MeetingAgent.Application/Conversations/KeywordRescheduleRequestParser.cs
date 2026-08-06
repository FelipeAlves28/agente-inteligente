using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MeetingAgent.Application.Conversations;

/// <summary>
/// Parser determinístico (RNF07) da data/horário informados pelo cliente (RF41).
/// Reconhece termos relativos ("hoje", "amanhã", "depois de amanhã"), dias da semana,
/// "dia N" e horários ("16h", "16:30", "às 10", "3 da tarde"), resolvendo tudo em
/// horário local da operação (RF40).
/// </summary>
public sealed partial class KeywordRescheduleRequestParser : IRescheduleRequestParser
{
    private static readonly Dictionary<string, DayOfWeek> Weekdays = new(StringComparer.Ordinal)
    {
        ["domingo"] = DayOfWeek.Sunday,
        ["segunda"] = DayOfWeek.Monday,
        ["terca"] = DayOfWeek.Tuesday,
        ["quarta"] = DayOfWeek.Wednesday,
        ["quinta"] = DayOfWeek.Thursday,
        ["sexta"] = DayOfWeek.Friday,
        ["sabado"] = DayOfWeek.Saturday
    };

    public RescheduleRequest Parse(string message, DateTime nowLocal)
    {
        if (string.IsNullOrWhiteSpace(message))
            return RescheduleRequest.None;

        var normalized = Normalize(message);
        var date = ResolveDate(normalized, nowLocal);
        var time = ResolveTime(normalized);

        return new RescheduleRequest(date, time);
    }

    private static DateOnly? ResolveDate(string text, DateTime nowLocal)
    {
        var today = DateOnly.FromDateTime(nowLocal);

        if (text.Contains("depois de amanha"))
            return today.AddDays(2);

        if (text.Contains("amanha"))
            return today.AddDays(1);

        if (text.Contains("hoje"))
            return today;

        var dayOfMonth = DayOfMonthPattern().Match(text);
        if (dayOfMonth.Success && int.TryParse(dayOfMonth.Groups[1].Value, out var day) && day is >= 1 and <= 31)
            return ResolveDayOfMonth(day, today);

        foreach (var (name, weekday) in Weekdays)
        {
            if (text.Contains(name))
                return NextWeekday(today, weekday);
        }

        return null;
    }

    private static DateOnly ResolveDayOfMonth(int day, DateOnly today)
    {
        if (day >= today.Day)
            return new DateOnly(today.Year, today.Month, Math.Min(day, DateTime.DaysInMonth(today.Year, today.Month)));

        var nextMonth = today.AddMonths(1);
        return new DateOnly(nextMonth.Year, nextMonth.Month, Math.Min(day, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month)));
    }

    private static DateOnly NextWeekday(DateOnly today, DayOfWeek target)
    {
        var delta = ((int)target - (int)today.DayOfWeek + 7) % 7;
        return today.AddDays(delta == 0 ? 7 : delta);
    }

    private static TimeOnly? ResolveTime(string text)
    {
        // Cada padrão exige um indicador explícito de horário para não confundir com
        // números soltos (ex.: "dia 11"). A ordem prioriza o formato mais específico.
        var match = HourWithMinutesPattern().Match(text);   // 16:30, 16h30
        if (!match.Success)
            match = HourMarkerPattern().Match(text);        // 16h, 16 horas
        if (!match.Success)
            match = HourPrefixedPattern().Match(text);      // as 16, às 16:30
        if (!match.Success)
            match = HourPeriodPattern().Match(text);        // 3 da tarde

        if (!match.Success || !int.TryParse(match.Groups["h"].Value, out var hour))
            return null;

        var minute = 0;
        if (match.Groups["m"].Success && int.TryParse(match.Groups["m"].Value, out var parsedMinute))
            minute = parsedMinute;

        hour = ApplyPeriod(text, hour);

        if (hour is < 0 or > 23 || minute is < 0 or > 59)
            return null;

        return new TimeOnly(hour, minute);
    }

    private static int ApplyPeriod(string text, int hour)
    {
        if ((text.Contains("tarde") || text.Contains("noite")) && hour < 12)
            return hour + 12;

        return hour;
    }

    private static string Normalize(string message)
    {
        var lower = message.ToLower(CultureInfo.InvariantCulture);
        var decomposed = lower.Normalize(NormalizationForm.FormD);
        var builder = new System.Text.StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    // "dia 11", "dia 06"
    [GeneratedRegex(@"\bdia\s+(\d{1,2})\b")]
    private static partial Regex DayOfMonthPattern();

    // "16:30", "16h30"
    [GeneratedRegex(@"\b(?<h>\d{1,2})[:h](?<m>\d{2})\b")]
    private static partial Regex HourWithMinutesPattern();

    // "16h", "16 h", "16 horas", "16hrs"
    [GeneratedRegex(@"\b(?<h>\d{1,2})\s*h(?:oras?|rs?)?\b")]
    private static partial Regex HourMarkerPattern();

    // "as 16", "as 16:30"
    [GeneratedRegex(@"\bas\s+(?<h>\d{1,2})(?::(?<m>\d{2}))?\b")]
    private static partial Regex HourPrefixedPattern();

    // "3 da tarde", "10 da manha"
    [GeneratedRegex(@"\b(?<h>\d{1,2})\s+da\s+(?:manha|tarde|noite)\b")]
    private static partial Regex HourPeriodPattern();
}
