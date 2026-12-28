using System.Net;
using Collectbl.Library.Enums;
using Collectbl.WebApi.Extensions.Mvc;
using Collectbl.WebApi.Features.Catalog;
using Collectbl.WebApi.Features.Users.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace Collectbl.WebApi.Features.Health;

/// <summary>Whether the WebApi and its database answer, which catalog is in use and whether the price guide is on.</summary>
public sealed class HealthDTO
{
    /// <summary>Gets or sets a value indicating whether everything works.</summary>
    public bool Ok { get; set; }

    /// <summary>Gets or sets the catalog in use (IGDB, or none).</summary>
    public CatalogSource Source { get; set; }

    /// <summary>Gets or sets what went wrong, when something did.</summary>
    public string? Problem { get; set; }

    /// <summary>Gets or sets a value indicating whether the price guide is on (an eBay keyset is set).</summary>
    public bool PricesEnabled { get; set; }

    /// <summary>Gets or sets the eBay sites the price guide reads.</summary>
    public List<string> Sites { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether photos can be read (a Gemini key is set).</summary>
    public bool AiEnabled { get; set; }
}

/// <summary>Health check for the Website and Docker.</summary>
/// <param name="userRepository">Accounts (a cheap database call).</param>
/// <param name="catalog">The catalog in use.</param>
/// <param name="options">The price guide's settings.</param>
[Authorize]
[Route("health")]
[ApiController]
internal sealed class HealthController(IUserRepository userRepository, IGameCatalog catalog, Microsoft.Extensions.Options.IOptions<CollectblOptions> options) : InternalControllerBase
{
    /// <summary>Checks the WebApi and its database.</summary>
    /// <returns>The health.</returns>
    [HttpGet]
    [ProducesResponseType<HealthDTO>((int)HttpStatusCode.OK)]
    [SwaggerOperation(Summary = "HealthGet", OperationId = "HealthGet")]
    public async Task<ActionResult<HealthDTO>> HealthGetAsync()
    {
        try
        {
            await userRepository.CountAsync();
            return Ok(new HealthDTO { Ok = true, Source = catalog.Source, PricesEnabled = options.Value.HasEbay, Sites = [.. options.Value.Marketplaces], AiEnabled = options.Value.HasAi });
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            return Ok(new HealthDTO
            {
                Ok = false,
                Source = catalog.Source,
                Problem = "The database doesn't answer: " + exception.Message,
                PricesEnabled = options.Value.HasEbay,
                Sites = [.. options.Value.Marketplaces],
                AiEnabled = options.Value.HasAi,
            });
        }
    }
}
