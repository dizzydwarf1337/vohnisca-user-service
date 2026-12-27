namespace Domain.Models.Schedule;

public static class LocalTime
{
    public static bool Knows(string? zone) => zone is { Length: > 0 and <= 64 } && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _);

    public static DateTime Of(DateTime utc, string zone)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById(zone));

    // The hour the clocks skip in spring is an hour later; of the one they repeat in autumn, the first.
    public static DateTime ToUtc(DateOnly date, TimeOnly time, string zone)
    {
        var info = TimeZoneInfo.FindSystemTimeZoneById(zone);
        var local = date.ToDateTime(time);
        if (info.IsInvalidTime(local)) local = local.AddHours(1);
        var offset = info.IsAmbiguousTime(local) ? info.GetAmbiguousTimeOffsets(local).Max() : info.GetUtcOffset(local);
        return DateTime.SpecifyKind(local - offset, DateTimeKind.Utc);
    }
}
