namespace CasoPractico2_VargasAnaCarolina.Services;
public static class Calendario
{
    public const string Zona = "America/Costa_Rica";
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById(Zona);
    public static DateOnly Hoy => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZone).DateTime);
}
