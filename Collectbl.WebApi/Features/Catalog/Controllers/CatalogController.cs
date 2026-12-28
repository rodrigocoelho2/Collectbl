using System.Net;
using System.Net.Mime;
using Collectbl.Library.Validation;
using Collectbl.WebApi.Extensions.Mvc;
using Collectbl.WebApi.Extensions.Services;
using Collectbl.WebApi.Features.Catalog.Models.DTOs;
using Collectbl.WebApi.Features.Catalog.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace Collectbl.WebApi.Features.Catalog.Controllers;

/// <summary>
/// Looking things up to add them: the game catalog (IGDB) and barcodes. Only the Website calls this (x-api-key).
/// </summary>
/// <param name="catalogService">The lookups.</param>
[Authorize]
[Route("catalog")]
[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ApiValidationProblemDetails))]
[ProducesResponseType((int)HttpStatusCode.BadRequest)]
internal sealed class CatalogController(ICatalogService catalogService) : InternalControllerBase
{
    /// <summary>Searches the catalog.</summary>
    /// <param name="query">The text typed.</param>
    /// <param name="platform">Only games on this platform.</param>
    /// <returns>The games.</returns>
    [HttpGet("search")]
    [ProducesResponseType<CatalogSearchDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "CatalogSearch", OperationId = "CatalogSearch")]
    public async Task<ActionResult<CatalogSearchDTO>> CatalogSearchAsync(string? query, string? platform) =>
        (await catalogService.SearchAsync(query, platform)).ToActionResult();

    /// <summary>What a barcode is.</summary>
    /// <param name="code">The digits under the barcode.</param>
    /// <returns>The title and the words to search.</returns>
    [HttpGet("barcode")]
    [ProducesResponseType<BarcodeDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "CatalogBarcode", OperationId = "CatalogBarcode")]
    public async Task<ActionResult<BarcodeDTO>> CatalogBarcodeAsync(string? code) => (await catalogService.BarcodeAsync(code)).ToActionResult();

    /// <summary>Recognises the games in a photo.</summary>
    /// <param name="item">The photo.</param>
    /// <returns>The games.</returns>
    [HttpPost("shelf")]
    [ProducesResponseType<ShelfDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "CatalogShelf", OperationId = "CatalogShelf")]
    public async Task<ActionResult<ShelfDTO>> CatalogShelfAsync(ShelfRequest item) => (await catalogService.ShelfAsync(item)).ToActionResult();
}
