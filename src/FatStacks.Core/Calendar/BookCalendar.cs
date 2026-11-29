namespace FatStacks.Core.Calendar;

public sealed class BookCalendar(string timeZoneId, TimeProvider? clock = null)
{
    private readonly TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime((clock ?? TimeProvider.System).GetUtcNow(), zone).DateTime);
    public static DateOnly ApplyShortcut(char shortcut, DateOnly current, DateOnly today) => shortcut switch
    {
        '-' => current.AddDays(-1),
        '+' => current.AddDays(1),
        't' or 'T' => today,
        _ => throw new ArgumentOutOfRangeException(nameof(shortcut))
    };

    public DateOnly Cutoff => Today.AddDays(-89);
}
