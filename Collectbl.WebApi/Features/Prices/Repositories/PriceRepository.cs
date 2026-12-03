using Collectbl.WebApi.Extensions.Data;
using Collectbl.WebApi.Features.Prices.Models.Entities;

namespace Collectbl.WebApi.Features.Prices.Repositories;

/// <summary>
/// The price guide (dbo.ProductPrice, dbo.ProductPriceDay).
/// </summary>
internal interface IPriceRepository
{
    /// <summary>The products to check now.</summary>
    /// <param name="checkedBefore">Products checked after this (UTC) are left alone.</param>
    /// <param name="take">How many at most.</param>
    /// <returns>The products, never-checked first.</returns>
    Task<List<PriceTargetRow>> TargetsAsync(DateTime checkedBefore, int take);

    /// <summary>One product, as the guide needs it.</summary>
    /// <param name="productId">The product.</param>
    /// <returns>The product, or null.</returns>
    Task<PriceTargetRow?> GetAsync(int productId);

    /// <summary>Keeps what a check found (or, with a problem, only that it failed).</summary>
    /// <param name="save">The check.</param>
    /// <returns>A task.</returns>
    Task SaveAsync(PriceSave save);

    /// <summary>A product's price on every day since a day.</summary>
    /// <param name="productId">The product.</param>
    /// <param name="from">The first day.</param>
    /// <returns>The days, oldest first.</returns>
    Task<List<PriceDayRow>> HistoryAsync(int productId, DateOnly from);

    /// <summary>Sets the words searched for a product (null: from its name).</summary>
    /// <param name="productId">The product.</param>
    /// <param name="query">The words.</param>
    /// <returns>A task.</returns>
    Task SetQueryAsync(int productId, string? query);
}

/// <summary>What a check of the price guide found.</summary>
/// <param name="ProductID">The product.</param>
/// <param name="Loose">The loose price.</param>
/// <param name="LooseCount">From how many listings.</param>
/// <param name="Complete">The complete-in-box price.</param>
/// <param name="CompleteCount">From how many listings.</param>
/// <param name="Sealed">The sealed price.</param>
/// <param name="SealedCount">From how many listings.</param>
/// <param name="Currency">The currency.</param>
/// <param name="Marketplace">The sites searched.</param>
/// <param name="Query">The words searched.</param>
/// <param name="Listings">The listings used (JSON).</param>
/// <param name="Problem">Why the check failed (null: it worked).</param>
/// <param name="Day">The local day of the check.</param>
internal sealed record PriceSave(
    int ProductID,
    decimal? Loose,
    int LooseCount,
    decimal? Complete,
    int CompleteCount,
    decimal? Sealed,
    int SealedCount,
    string Currency,
    string Marketplace,
    string Query,
    string? Listings,
    string? Problem,
    DateOnly Day);

/// <summary>
/// The price guide in SQL Server (stored procedures in Collectbl.Database/StoredProcedures/Prices).
/// </summary>
/// <param name="connectionFactory">Opens connections.</param>
internal sealed class PriceRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), IPriceRepository
{
    /// <inheritdoc />
    public Task<List<PriceTargetRow>> TargetsAsync(DateTime checkedBefore, int take) =>
        QueryAsync<PriceTargetRow>("[dbo].[PriceTargets]", new { CheckedBefore = checkedBefore, Take = take });

    /// <inheritdoc />
    public Task<PriceTargetRow?> GetAsync(int productId) =>
        QuerySingleOrDefaultAsync<PriceTargetRow>("[dbo].[ProductGet]", new { ProductID = productId });

    /// <inheritdoc />
    public Task SaveAsync(PriceSave save) => ExecuteAsync("[dbo].[PriceSave]", new
    {
        save.ProductID,
        save.Loose,
        LooseCount = (short)Math.Min(save.LooseCount, short.MaxValue),
        save.Complete,
        CompleteCount = (short)Math.Min(save.CompleteCount, short.MaxValue),
        save.Sealed,
        SealedCount = (short)Math.Min(save.SealedCount, short.MaxValue),
        save.Currency,
        save.Marketplace,
        Query = Cut(save.Query, 200),
        save.Listings,
        Problem = save.Problem is null ? null : Cut(save.Problem, 300),
        Day = Date(save.Day),
    });

    /// <inheritdoc />
    public Task<List<PriceDayRow>> HistoryAsync(int productId, DateOnly from) =>
        QueryAsync<PriceDayRow>("[dbo].[ProductPriceHistory]", new { ProductID = productId, From = Date(from) });

    /// <inheritdoc />
    public Task SetQueryAsync(int productId, string? query) =>
        ExecuteAsync("[dbo].[ProductSetQuery]", new { ProductID = productId, SearchQuery = query });

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..length];
}
