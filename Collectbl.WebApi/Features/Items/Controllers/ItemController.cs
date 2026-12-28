using System.Net;
using System.Net.Mime;
using Collectbl.Library.Validation;
using Collectbl.WebApi.Extensions.Mvc;
using Collectbl.WebApi.Extensions.Services;
using Collectbl.WebApi.Features.Items.Models.DTOs;
using Collectbl.WebApi.Features.Items.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace Collectbl.WebApi.Features.Items.Controllers;

/// <summary>
/// The collection: the shelf, the wishlist, an item's page and its price. Only the Website calls this (x-api-key).
/// </summary>
/// <param name="logger">Logger.</param>
/// <param name="itemService">The collection.</param>
[Authorize]
[Route("items")]
[ApiController]
[Consumes(MediaTypeNames.Application.Json)]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ApiValidationProblemDetails))]
[ProducesResponseType((int)HttpStatusCode.BadRequest)]
[ProducesResponseType((int)HttpStatusCode.NotFound)]
internal sealed class ItemController(ILogger<ItemController> logger, IItemService itemService) : InternalControllerBase
{
    /// <summary>Every item of an account.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The items.</returns>
    [HttpGet]
    [ProducesResponseType<CollectionDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsList", OperationId = "ItemsList")]
    public async Task<ActionResult<CollectionDTO>> ItemsListAsync(string userId) => (await itemService.ListAsync(userId)).ToActionResult();

    /// <summary>The home page.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The value and what stands out.</returns>
    [HttpGet("home")]
    [ProducesResponseType<HomeDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsHome", OperationId = "ItemsHome")]
    public async Task<ActionResult<HomeDTO>> ItemsHomeAsync(string userId) => (await itemService.HomeAsync(userId)).ToActionResult();

    /// <summary>One item's page.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>The item, its price history and listings.</returns>
    [HttpGet("detail")]
    [ProducesResponseType<ItemDetailDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsDetail", OperationId = "ItemsDetail")]
    public async Task<ActionResult<ItemDetailDTO>> ItemsDetailAsync(string userId, long itemId) => (await itemService.DetailAsync(userId, itemId)).ToActionResult();

    /// <summary>Adds an item or changes one.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item.</returns>
    [HttpPost]
    [ProducesResponseType<ItemDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsSave", OperationId = "ItemsSave")]
    public async Task<ActionResult<ItemDTO>> ItemsSaveAsync(ItemSaveRequest item)
    {
        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("ItemsSave [ItemId={ItemId}, Kind={Kind}, Platform={Platform}]", item.ItemId, item.Kind, item.PlatformKey);

        return (await itemService.SaveAsync(item)).ToActionResult();
    }

    /// <summary>Sets what a copy has.</summary>
    /// <param name="item">The parts.</param>
    /// <returns>The item.</returns>
    [HttpPost("parts")]
    [ProducesResponseType<ItemDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsParts", OperationId = "ItemsParts")]
    public async Task<ActionResult<ItemDTO>> ItemsPartsAsync(ItemPartsRequest item) => (await itemService.PartsAsync(item)).ToActionResult();

    /// <summary>Checks an item's price on eBay now, or with other search words.</summary>
    /// <param name="item">The item and the words.</param>
    /// <returns>The item's page.</returns>
    [HttpPost("price")]
    [ProducesResponseType<ItemDetailDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsPrice", OperationId = "ItemsPrice")]
    public async Task<ActionResult<ItemDetailDTO>> ItemsPriceAsync(ItemPriceRequest item) => (await itemService.PriceAsync(item)).ToActionResult();

    /// <summary>Checks every price of an account on eBay now, in the background.</summary>
    /// <param name="item">The account.</param>
    /// <returns>How many products are being checked.</returns>
    [HttpPost("check")]
    [ProducesResponseType<ItemCheckDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsCheck", OperationId = "ItemsCheck")]
    public async Task<ActionResult<ItemCheckDTO>> ItemsCheckAsync(ItemCheckRequest item) => (await itemService.CheckAllAsync(item)).ToActionResult();

    /// <summary>Says whether a listing is the same thing as an item; the price is worked out again at once.</summary>
    /// <param name="item">The listing and what it is.</param>
    /// <returns>The item's page.</returns>
    [HttpPost("listing")]
    [ProducesResponseType<ItemDetailDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsListing", OperationId = "ItemsListing")]
    public async Task<ActionResult<ItemDetailDTO>> ItemsListingAsync(ItemListingRequest item) => (await itemService.ListingAsync(item)).ToActionResult();

    /// <summary>The listings the guide isn't sure of (Check).</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The questions.</returns>
    [HttpGet("questions")]
    [ProducesResponseType<QuestionsDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsQuestions", OperationId = "ItemsQuestions")]
    public async Task<ActionResult<QuestionsDTO>> ItemsQuestionsAsync(string userId) => (await itemService.QuestionsAsync(userId)).ToActionResult();

    /// <summary>Takes an item away.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="itemId">The item.</param>
    /// <returns>The item's id.</returns>
    [HttpDelete]
    [ProducesResponseType<string>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "ItemsDelete", OperationId = "ItemsDelete")]
    public async Task<ActionResult<string>> ItemsDeleteAsync(string userId, long itemId)
    {
        if (logger.IsEnabled(LogLevel.Information))
            logger.LogInformation("ItemsDelete [ItemId={ItemId}]", itemId);

        return (await itemService.DeleteAsync(userId, itemId)).ToActionResult();
    }
}
