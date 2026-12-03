using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features.Prices.Services;
using Collectbl.WebApi.Features.Users.Repositories;
using Collectbl.WebApi.Features.Values.Services;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi.Features.Jobs;

/// <summary>
/// What Collectbl does on its own, once a day from 05:00 (local time): checks the price of everything someone owns or
/// wants that wasn't checked in the last Collectbl:PriceRefreshHours, then keeps the day's value of every collection
/// for the chart on Home. It looks every hour whether today's run is due, so a NAS that was off at 05:00 catches up.
/// </summary>
/// <param name="services">The services (all singletons).</param>
/// <param name="options">Whether the jobs run.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">Logger.</param>
internal sealed class CollectblJobs(
    IServiceProvider services,
    IOptions<CollectblOptions> options,
    TimeProvider timeProvider,
    ILogger<CollectblJobs> logger) : BackgroundService
{
    /// <summary>The local hour the daily run starts from.</summary>
    internal const int RunHour = 5;

    private DateOnly _lastRun = DateOnly.MinValue;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.JobsEnabled)
        {
            logger.LogInformation("Background jobs are off (Collectbl:JobsEnabled = false).");
            return;
        }

        // Let the database deploy and the website come up first.
        await Task.Delay(TimeSpan.FromMinutes(2), timeProvider, stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), timeProvider);
        do
        {
            try
            {
                await RunIfDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The daily run failed; it is tried again in an hour.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Whether the daily run is due.</summary>
    /// <param name="now">The local time now.</param>
    /// <param name="lastRun">The day it last ran.</param>
    /// <returns>True from <see cref="RunHour"/> on a day it hasn't run yet.</returns>
    internal static bool IsDue(DateTime now, DateOnly lastRun) => now.Hour >= RunHour && DateOnly.FromDateTime(now) > lastRun;

    private async Task RunIfDueAsync(CancellationToken cancellationToken)
    {
        var days = services.GetRequiredService<LocalDays>();
        if (!IsDue(days.Now, _lastRun))
        {
            return;
        }

        var prices = services.GetRequiredService<PriceService>();
        if (prices.Enabled)
        {
            var (done, failed) = await prices.RefreshDueAsync(cancellationToken);
            logger.LogInformation("Price guide: {Done} products checked on eBay ({Failed} failed).", done, failed);
        }

        var values = services.GetRequiredService<ValueService>();
        foreach (var user in await services.GetRequiredService<IUserRepository>().ListAsync())
        {
            await values.SnapshotAsync(user.UserUniqueID);
        }

        _lastRun = days.Today;
    }
}
