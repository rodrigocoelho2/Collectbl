using Collectbl.Library.Enums;

namespace Collectbl.WebApi.Features.Catalog;

/// <summary>
/// A game as the catalog describes it.
/// </summary>
internal sealed class CatalogGame
{
    /// <summary>Gets or sets IGDB's id.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the cover's IGDB image id.</summary>
    public string? CoverImageId { get; set; }

    /// <summary>Gets or sets the year it first came out.</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets the platforms it came out on that Collectbl knows (keys of Collectbl.Library.Platforms).</summary>
    public List<string> Platforms { get; set; } = [];
}

/// <summary>
/// Thrown when the catalog can't be reached (network, credentials); the message says why.
/// </summary>
/// <param name="message">What went wrong.</param>
/// <param name="inner">The cause.</param>
internal sealed class CatalogUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Where games are looked up: IGDB, or nothing (then everything is typed in by hand).
/// </summary>
internal interface IGameCatalog
{
    /// <summary>Gets where the games come from.</summary>
    CatalogSource Source { get; }

    /// <summary>
    /// Searches games by name, best match first.
    /// </summary>
    /// <param name="query">The text typed.</param>
    /// <param name="platformKey">Only games on this platform (null: any platform Collectbl knows).</param>
    /// <param name="take">How many at most.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The games.</returns>
    Task<List<CatalogGame>> SearchAsync(string query, string? platformKey, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// One game by its id.
    /// </summary>
    /// <param name="id">IGDB's id.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The game, or null.</returns>
    Task<CatalogGame?> GetAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// No catalog (no Twitch credentials): searches find nothing, and games are added by name and platform.
/// </summary>
internal sealed class NoCatalog : IGameCatalog
{
    /// <inheritdoc />
    public CatalogSource Source => CatalogSource.None;

    /// <inheritdoc />
    public Task<List<CatalogGame>> SearchAsync(string query, string? platformKey, int take, CancellationToken cancellationToken = default) =>
        Task.FromResult(new List<CatalogGame>());

    /// <inheritdoc />
    public Task<CatalogGame?> GetAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<CatalogGame?>(null);
}
