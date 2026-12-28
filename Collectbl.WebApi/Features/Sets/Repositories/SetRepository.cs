using Collectbl.WebApi.Extensions.Data;

namespace Collectbl.WebApi.Features.Sets.Repositories;

/// <summary>
/// The products that price the games of the sets nobody has yet (dbo.SetProduct).
/// </summary>
internal interface ISetRepository
{
    /// <summary>Every one, with its price guide.</summary>
    /// <returns>The products.</returns>
    Task<List<SetProductRow>> ListAsync();

    /// <summary>Says which product prices a game of a set.</summary>
    /// <param name="entryKey">The game's key in the set.</param>
    /// <param name="productId">The product.</param>
    /// <returns>A task.</returns>
    Task SaveAsync(string entryKey, int productId);
}

/// <summary>A product that prices a game of a set.</summary>
public sealed class SetProductRow
{
    /// <summary>Gets or sets the game's key in the set.</summary>
    public string EntryKey { get; set; } = string.Empty;

    /// <summary>Gets or sets the product.</summary>
    public int ProductID { get; set; }

    /// <summary>Gets or sets IGDB's id.</summary>
    public int? IgdbID { get; set; }

    /// <summary>Gets or sets its name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets its cover.</summary>
    public string? CoverImageID { get; set; }

    /// <summary>Gets or sets the year it came out.</summary>
    public short? ReleaseYear { get; set; }

    /// <summary>Gets or sets the loose price.</summary>
    public decimal? Loose { get; set; }

    /// <summary>Gets or sets the complete price.</summary>
    public decimal? Complete { get; set; }

    /// <summary>Gets or sets the sealed price.</summary>
    public decimal? Sealed { get; set; }

    /// <summary>Gets or sets when eBay was last asked (UTC).</summary>
    public DateTime? CheckedAt { get; set; }
}

/// <summary>
/// The sets' products in SQL Server (stored procedures in Collectbl.Database/StoredProcedures/Sets).
/// </summary>
/// <param name="connectionFactory">Opens connections.</param>
internal sealed class SetRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), ISetRepository
{
    /// <inheritdoc />
    public Task<List<SetProductRow>> ListAsync() => QueryAsync<SetProductRow>("[dbo].[SetProductList]", new { });

    /// <inheritdoc />
    public Task SaveAsync(string entryKey, int productId) => ExecuteAsync("[dbo].[SetProductSave]", new { EntryKey = entryKey, ProductID = productId });
}
