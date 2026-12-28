using System.Net;
using System.Net.Mime;
using Collectbl.Library.Validation;
using Collectbl.WebApi.Extensions.Mvc;
using Collectbl.WebApi.Extensions.Services;
using Collectbl.WebApi.Features.Sets.Models.DTOs;
using Collectbl.WebApi.Features.Sets.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace Collectbl.WebApi.Features.Sets.Controllers;

/// <summary>
/// The sets worth finishing. Only the Website calls this (x-api-key).
/// </summary>
/// <param name="setService">The sets.</param>
[Authorize]
[Route("sets")]
[ApiController]
[Produces(MediaTypeNames.Application.Json)]
[ProducesErrorResponseType(typeof(ApiValidationProblemDetails))]
[ProducesResponseType((int)HttpStatusCode.BadRequest)]
internal sealed class SetController(ISetService setService) : InternalControllerBase
{
    /// <summary>The sets an account has at least one game of.</summary>
    /// <param name="userId">The account.</param>
    /// <returns>The sets.</returns>
    [HttpGet]
    [ProducesResponseType<SetsDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "SetsList", OperationId = "SetsList")]
    public async Task<ActionResult<SetsDTO>> SetsListAsync(string userId) => (await setService.ListAsync(userId)).ToActionResult();
}
