using Collectbl.Library.Enums;
using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features.Items.Repositories;
using Collectbl.WebApi.Features.Items.Services;
using Collectbl.WebApi.Features.Values.Repositories;

namespace Collectbl.WebApi.Features.Values.Services;

/// <summary>
/// Keeps each day's value of a collection, for the chart on Home: after the daily price check for everyone, and for
/// one account whenever its collection changes (the day's last figure wins).
/// </summary>
/// <param name="itemRepository">Items.</param>
/// <param name="valueRepository">Days of value.</param>
/// <param name="days">Today, locally.</param>
internal sealed class ValueService(IItemRepository itemRepository, IValueRepository valueRepository, LocalDays days)
{
    /// <summary>
    /// Works out what an account's owned items are worth today and keeps it.
    /// </summary>
    /// <param name="userId">The account.</param>
    /// <returns>A task.</returns>
    public async Task SnapshotAsync(Guid userId)
    {
        var today = days.Today;
        var items = (await itemRepository.ListAsync(userId, today))
            .Where(static row => row.Status == (byte)ItemStatus.Owned)
            .Select(ItemRules.ToDTO)
            .ToList();

        // Nothing on the shelf yet and nothing kept before: no point on the chart.
        if (items.Count == 0 && (await valueRepository.HistoryAsync(userId, today.AddDays(-1))).Count == 0)
        {
            return;
        }

        await valueRepository.SaveAsync(
            userId,
            today,
            items.Sum(static i => i.Value ?? 0m),
            items.Sum(static i => i.PaidPrice ?? 0m),
            items.Count);
    }
}
