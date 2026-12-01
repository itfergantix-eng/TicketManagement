using System.Globalization;

namespace ITWorkboard.Core;

public enum ReportPreset { ThisWeek, LastWeek, ThisMonth, LastMonth, Custom }
public enum ReportTemplate { Weekly, Monthly }

public sealed record ReportPeriod(DateOnly Start, DateOnly End, ReportPreset Preset, TimeZoneInfo Zone)
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    public static ReportPeriod Resolve(ReportPreset preset, DateOnly today, TimeZoneInfo zone,
        DateOnly? customStart = null, DateOnly? customEnd = null)
    {
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var firstOfMonth = new DateOnly(today.Year, today.Month, 1);
        var (start, end) = preset switch
        {
            ReportPreset.ThisWeek => (monday, monday.AddDays(6)),
            ReportPreset.LastWeek => (monday.AddDays(-7), monday.AddDays(-1)),
            ReportPreset.ThisMonth => (firstOfMonth, firstOfMonth.AddMonths(1).AddDays(-1)),
            ReportPreset.LastMonth => (firstOfMonth.AddMonths(-1), firstOfMonth.AddDays(-1)),
            ReportPreset.Custom when customStart.HasValue && customEnd.HasValue => (customStart.Value, customEnd.Value),
            _ => throw new ArgumentException("Isi tanggal awal dan akhir yang valid (YYYY-MM-DD).")
        };
        if (start > end || end == DateOnly.MaxValue)
        {
            throw new ArgumentException("Periksa rentang. Tanggal akhir harus sama atau sesudah tanggal awal dan memiliki hari berikutnya.");
        }

        return new ReportPeriod(start, end, preset, zone);
    }

    public (DateTimeOffset Start, DateTimeOffset EndExclusive) UtcRange() =>
        (UtcBoundary(Start, Zone), UtcBoundary(End.AddDays(1), Zone));

    public DateOnly LocalDate(DateTimeOffset instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);

    public DateTimeOffset StartOfDay(DateOnly date) => UtcBoundary(date, Zone);

    public string DisplayRange()
    {
        if (Start == End) return End.ToString("d MMMM yyyy", Indonesian);
        if (Start.Year == End.Year && Start.Month == End.Month)
        {
            return $"{Start.Day}–{End.ToString("d MMMM yyyy", Indonesian)}";
        }

        var startFormat = Start.Year == End.Year ? "d MMMM" : "d MMMM yyyy";
        return $"{Start.ToString(startFormat, Indonesian)}–{End.ToString("d MMMM yyyy", Indonesian)}";
    }

    private static DateTimeOffset UtcBoundary(DateOnly date, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local))
        {
            var lastInvalid = local;
            var firstValid = local.AddMinutes(1);
            while (zone.IsInvalidTime(firstValid))
            {
                lastInvalid = firstValid;
                firstValid = firstValid.AddMinutes(1);
            }

            while (firstValid.Ticks - lastInvalid.Ticks > 1)
            {
                var middle = lastInvalid.AddTicks((firstValid.Ticks - lastInvalid.Ticks) / 2);
                if (zone.IsInvalidTime(middle)) lastInvalid = middle;
                else firstValid = middle;
            }
            local = firstValid;
        }

        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
