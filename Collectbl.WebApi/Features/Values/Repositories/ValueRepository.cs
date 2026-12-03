using Collectbl.WebApi.Extensions.Data;

namespace Collectbl.WebApi.Features.Values.Repositories;

/// <summary>A collection's value on a day (dbo.ValueDay).</summary>
public sealed class ValueDayRow
{
    /// <summary>Gets or sets the day.</summary>
    public DateTime Day { get; set; }

    /// <summary>Gets or sets the value.</summary>
    public decimal Value { get; set; }

    /// <summary>Gets or sets what had been paid.</summary>
    public decimal Paid { get; set; }

    /// <summary>Gets or sets how many items.</summary>
    public int Items { get; set; }
}

/// <summary>
/// Each day's value of a collection (dbo.ValueDay).
/// </summary>
internal interface IValueRepository
{
    /// <summary>Keeps a day's value.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="day">The day.</param>
    /// <param name="value">What the collection is worth.</param>
    /// <param name="paid">What was paid for it.</param>
    /// <param name="items">How many items.</param>
    /// <returns>A task.</returns>
    Task SaveAsync(Guid userId, DateOnly day, decimal value, decimal paid, int items);

    /// <summary>The value on every day since a day.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="from">The first day.</param>
    /// <returns>The days, oldest first.</returns>
    Task<List<ValueDayRow>> HistoryAsync(Guid userId, DateOnly from);
}

/// <summary>
/// Values in SQL Server (stored procedures in Collectbl.Database/StoredProcedures/Values).
/// </summary>
/// <param name="connectionFactory">Opens connections.</param>
internal sealed class ValueRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), IValueRepository
{
    private const decimal MaxValue = 999_999_999m;

    /// <inheritdoc />
    public Task SaveAsync(Guid userId, DateOnly day, decimal value, decimal paid, int items) =>
        ExecuteAsync("[dbo].[ValueDaySave]", new
        {
            UserUniqueID = userId,
            Day = Date(day),
            Value = Math.Min(value, MaxValue),
            Paid = Math.Min(paid, MaxValue),
            Items = items,
        });

    /// <inheritdoc />
    public Task<List<ValueDayRow>> HistoryAsync(Guid userId, DateOnly from) =>
        QueryAsync<ValueDayRow>("[dbo].[ValueHistory]", new { UserUniqueID = userId, From = Date(from) });
}
