using Collectbl.WebApi.Features;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi.Extensions.Time;

/// <summary>
/// Days as the household counts them (Collectbl:TimeZone, Europe/Lisbon by default): the day of a price check, of a
/// collection's value.
/// </summary>
internal sealed class LocalDays
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _zone;

    /// <summary>
    /// Reads the time zone (an unknown one falls back to the machine's).
    /// </summary>
    /// <param name="options">The options holding the time zone.</param>
    /// <param name="timeProvider">The clock.</param>
    public LocalDays(IOptions<CollectblOptions> options, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        try
        {
            _zone = string.IsNullOrWhiteSpace(options.Value.TimeZone) ? TimeZoneInfo.Local : TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            _zone = TimeZoneInfo.Local;
        }
    }

    /// <summary>Gets the local time now.</summary>
    public DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(_timeProvider.GetUtcNow().UtcDateTime, _zone);

    /// <summary>Gets today.</summary>
    public DateOnly Today => DateOnly.FromDateTime(Now);
}
