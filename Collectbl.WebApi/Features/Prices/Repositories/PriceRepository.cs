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

    /// <summary>Every listing kept for a product.</summary>
    /// <param name="productId">The product.</param>
    /// <returns>The listings, cheapest first.</returns>
    Task<List<ListingRow>> ListingsAsync(int productId);

    /// <summary>Keeps what the guide did with the listings.</summary>
    /// <param name="productId">The product.</param>
    /// <param name="rows">The listings, judged.</param>
    /// <param name="gone">The ids of the ones no longer for sale.</param>
    /// <param name="seen">Whether they were just seen for sale (false: judged again without asking eBay).</param>
    /// <returns>A task.</returns>
    Task SaveListingsAsync(int productId, IReadOnlyList<ListingRow> rows, IReadOnlyList<string> gone, bool seen);

    /// <summary>Keeps what a person said about a listing.</summary>
    /// <param name="productId">The product.</param>
    /// <param name="listingId">The listing.</param>
    /// <param name="verdict">What they said (ListingVerdict).</param>
    /// <returns>False when that listing isn't kept.</returns>
    Task<bool> VerdictAsync(int productId, string listingId, byte verdict);

    /// <summary>The listings of an account's products that have something to ask about, with the ones that count.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The listings, product by product.</returns>
    Task<List<ListingRow>> QuestionsAsync(Guid userId);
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
/// <param name="Checked">False when it was worked out again without asking eBay (the time of the last check stays).</param>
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
    DateOnly Day,
    bool Checked = true);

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
        save.Checked,
    });

    /// <inheritdoc />
    public Task<List<PriceDayRow>> HistoryAsync(int productId, DateOnly from) =>
        QueryAsync<PriceDayRow>("[dbo].[ProductPriceHistory]", new { ProductID = productId, From = Date(from) });

    /// <inheritdoc />
    public Task SetQueryAsync(int productId, string? query) =>
        ExecuteAsync("[dbo].[ProductSetQuery]", new { ProductID = productId, SearchQuery = query });

    /// <inheritdoc />
    public Task<List<ListingRow>> ListingsAsync(int productId) =>
        QueryAsync<ListingRow>("[dbo].[ListingList]", new { ProductID = productId });

    /// <inheritdoc />
    public Task SaveListingsAsync(int productId, IReadOnlyList<ListingRow> rows, IReadOnlyList<string> gone, bool seen) =>
        ExecuteAsync("[dbo].[ListingSave]", new
        {
            ProductID = productId,
            Rows = Json(rows.Select(static r => new
            {
                r.ListingID,
                r.Site,
                Title = Cut(r.Title, 200),
                r.Price,
                r.ConditionID,
                Url = r.Url is { Length: > 400 } ? null : r.Url,
                r.Tier,
                r.State,
                Reason = r.Reason is null ? null : Cut(r.Reason, 120),
            })),
            Gone = Json(gone),
            Seen = seen,
        });

    /// <inheritdoc />
    public async Task<bool> VerdictAsync(int productId, string listingId, byte verdict) =>
        await ExecuteScalarAsync<int>("[dbo].[ListingVerdict]", new { ProductID = productId, ListingID = listingId, Verdict = verdict }) == 1;

    /// <inheritdoc />
    public Task<List<ListingRow>> QuestionsAsync(Guid userId) =>
        QueryAsync<ListingRow>("[dbo].[ListingQuestions]", new { UserUniqueID = userId });

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..length];
}
