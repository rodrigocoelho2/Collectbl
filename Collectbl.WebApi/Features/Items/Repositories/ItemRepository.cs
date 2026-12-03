using Collectbl.WebApi.Extensions.Data;
using Collectbl.WebApi.Features.Items.Models.Entities;

namespace Collectbl.WebApi.Features.Items.Repositories;

/// <summary>
/// Products and the items on everyone's shelf (dbo.Product, dbo.Item).
/// </summary>
internal interface IItemRepository
{
    /// <summary>Finds a product by its key, or adds it.</summary>
    /// <param name="product">The product.</param>
    /// <returns>Its id.</returns>
    Task<int> UpsertProductAsync(ProductSave product);

    /// <summary>Adds an item (no id) or changes one.</summary>
    /// <param name="item">The item.</param>
    /// <returns>Its id; 0 when it isn't the account's (or the account is gone).</returns>
    Task<long> SaveAsync(ItemSave item);

    /// <summary>Sets what a copy has.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="hasItem">The cartridge, disc or console.</param>
    /// <param name="hasBox">The box.</param>
    /// <param name="hasManual">The manual.</param>
    /// <param name="hasExtras">The inserts.</param>
    /// <param name="isSealed">Still sealed.</param>
    /// <returns>False when it isn't the account's.</returns>
    Task<bool> PartsAsync(Guid userId, long itemId, bool hasItem, bool hasBox, bool hasManual, bool hasExtras, bool isSealed);

    /// <summary>Takes an item away.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>False when it isn't the account's.</returns>
    Task<bool> DeleteAsync(Guid userId, long itemId);

    /// <summary>Every item of an account.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="since">The day the trend compares with.</param>
    /// <returns>The items, newest first.</returns>
    Task<List<ItemRow>> ListAsync(Guid userId, DateOnly since);

    /// <summary>One item of an account, with the listings of its guide.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <param name="since">The day the trend compares with.</param>
    /// <returns>The item, or null.</returns>
    Task<ItemRow?> GetAsync(Guid userId, long itemId, DateOnly since);
}

/// <summary>A product to find or add.</summary>
/// <param name="ProductKey">Its key.</param>
/// <param name="Kind">ItemKind.</param>
/// <param name="IgdbID">IGDB's id.</param>
/// <param name="Name">The name.</param>
/// <param name="PlatformKey">The platform.</param>
/// <param name="Region">Region.</param>
/// <param name="Variant">The edition or colour.</param>
/// <param name="CoverImageID">The cover.</param>
/// <param name="ReleaseYear">The year.</param>
internal sealed record ProductSave(string ProductKey, byte Kind, int? IgdbID, string Name, string PlatformKey, byte Region, string? Variant, string? CoverImageID, short? ReleaseYear);

/// <summary>An item to add or change.</summary>
/// <param name="UserUniqueID">The account.</param>
/// <param name="ItemID">The item (null: a new one).</param>
/// <param name="ProductID">The product.</param>
/// <param name="Status">ItemStatus.</param>
/// <param name="HasItem">The cartridge, disc or console.</param>
/// <param name="HasBox">The box.</param>
/// <param name="HasManual">The manual.</param>
/// <param name="HasExtras">The inserts.</param>
/// <param name="IsSealed">Still sealed.</param>
/// <param name="Condition">ItemCondition.</param>
/// <param name="PaidPrice">What was paid.</param>
/// <param name="PaidOn">When.</param>
/// <param name="BoughtFrom">Where.</param>
/// <param name="Location">Where it sits.</param>
/// <param name="Notes">Notes.</param>
/// <param name="ManualValue">The value typed.</param>
/// <param name="TargetPrice">The alert price.</param>
internal sealed record ItemSave(
    Guid UserUniqueID,
    long? ItemID,
    int ProductID,
    byte Status,
    bool HasItem,
    bool HasBox,
    bool HasManual,
    bool HasExtras,
    bool IsSealed,
    byte? Condition,
    decimal? PaidPrice,
    DateOnly? PaidOn,
    string? BoughtFrom,
    string? Location,
    string? Notes,
    decimal? ManualValue,
    decimal? TargetPrice);

/// <summary>
/// Items in SQL Server (stored procedures in Collectbl.Database/StoredProcedures/Items).
/// </summary>
/// <param name="connectionFactory">Opens connections.</param>
internal sealed class ItemRepository(ISqlConnectionFactory connectionFactory) : RepositoryBase(connectionFactory), IItemRepository
{
    /// <inheritdoc />
    public Task<int> UpsertProductAsync(ProductSave product) => ExecuteScalarAsync<int>("[dbo].[ProductUpsert]", product);

    /// <inheritdoc />
    public Task<long> SaveAsync(ItemSave item) => ExecuteScalarAsync<long>("[dbo].[ItemSave]", new
    {
        item.UserUniqueID,
        item.ItemID,
        item.ProductID,
        item.Status,
        item.HasItem,
        item.HasBox,
        item.HasManual,
        item.HasExtras,
        item.IsSealed,
        item.Condition,
        item.PaidPrice,
        PaidOn = item.PaidOn is { } on ? Date(on) : (DateTime?)null,
        item.BoughtFrom,
        item.Location,
        item.Notes,
        item.ManualValue,
        item.TargetPrice,
    });

    /// <inheritdoc />
    public async Task<bool> PartsAsync(Guid userId, long itemId, bool hasItem, bool hasBox, bool hasManual, bool hasExtras, bool isSealed) =>
        await ExecuteScalarAsync<int>("[dbo].[ItemParts]", new
        {
            UserUniqueID = userId,
            ItemID = itemId,
            HasItem = hasItem,
            HasBox = hasBox,
            HasManual = hasManual,
            HasExtras = hasExtras,
            IsSealed = isSealed,
        }) == 1;

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid userId, long itemId) =>
        await ExecuteScalarAsync<int>("[dbo].[ItemDelete]", new { UserUniqueID = userId, ItemID = itemId }) == 1;

    /// <inheritdoc />
    public Task<List<ItemRow>> ListAsync(Guid userId, DateOnly since) =>
        QueryAsync<ItemRow>("[dbo].[ItemList]", new { UserUniqueID = userId, Since = Date(since) });

    /// <inheritdoc />
    public Task<ItemRow?> GetAsync(Guid userId, long itemId, DateOnly since) =>
        QuerySingleOrDefaultAsync<ItemRow>("[dbo].[ItemGet]", new { UserUniqueID = userId, ItemID = itemId, Since = Date(since) });
}
