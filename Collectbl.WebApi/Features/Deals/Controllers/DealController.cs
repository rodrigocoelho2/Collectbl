using System.Net;
using System.Net.Mime;
using Collectbl.Library.Validation;
using Collectbl.WebApi.Extensions.Mvc;
using Collectbl.WebApi.Extensions.Services;
using Collectbl.WebApi.Features.Deals.Models.DTOs;
using Collectbl.WebApi.Features.Deals.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace Collectbl.WebApi.Features.Deals.Controllers;

/// <summary>
/// Whether something seen in a shop is a good deal. Only the Website calls this (x-api-key).
/// </summary>
/// <param name="dealService">The deals.</param>
[Authorize]
[Route("deals")]
[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ApiValidationProblemDetails))]
[ProducesResponseType((int)HttpStatusCode.BadRequest)]
internal sealed class DealController(IDealService dealService) : InternalControllerBase
{
    /// <summary>What to know before paying for something.</summary>
    /// <param name="item">The thing.</param>
    /// <returns>What it goes for.</returns>
    [HttpPost]
    [ProducesResponseType<DealDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "DealsCheck", OperationId = "DealsCheck")]
    public async Task<ActionResult<DealDTO>> DealsCheckAsync(DealRequest item) => (await dealService.CheckAsync(item)).ToActionResult();
}
