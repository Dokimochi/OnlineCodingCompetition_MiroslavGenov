namespace OnlineCodingCompetition.Web.Infrastructure;

using System.Globalization;

/// <summary>
/// Превръща датите между UTC (в базата) и местното време на платформата (по подразбиране Europe/Sofia).
/// </summary>
public class AppTime
{
    private const string DefaultTimeZone = "Europe/Sofia";
    private static readonly CultureInfo Bulgarian = CultureInfo.GetCultureInfo("bg-BG");

    public AppTime(IConfiguration configuration)
    {
        var id = configuration["App:TimeZone"] ?? DefaultTimeZone;
        this.TimeZone = TimeZoneInfo.FindSystemTimeZoneById(id);
    }

    public TimeZoneInfo TimeZone { get; }

    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), this.TimeZone);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), this.TimeZone);

    public string Format(DateTime utc, string format = "dd.MM.yyyy HH:mm") =>
        this.ToLocal(utc).ToString(format, Bulgarian);

    public string Format(DateTime? utc, string format = "dd.MM.yyyy HH:mm") =>
        utc.HasValue ? this.Format(utc.Value, format) : "–";
}
