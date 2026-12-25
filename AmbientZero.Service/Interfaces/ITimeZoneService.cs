using AmbientZero.Service.Models.Result;

namespace AmbientZero.Service.Interfaces
{
    public interface ITimeZoneService
    {
        DateRangeTimezone GetSartTimezone(DateTime date, string timeZoneId);
        DateTime GetTimeFromTimezone(DateTime date, string timeZoneId);
        DateTime? GetTimeFromTimezone(string? date, string timeZoneId);
    }
}
