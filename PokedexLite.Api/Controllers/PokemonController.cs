using Microsoft.AspNetCore.Mvc;
using PokedexLite.Api.Services.Interfaces;

namespace PokedexLite.Api.Controllers;

/// <summary>
/// The Pokémon Controller.
/// </summary>
/// <param name="pokemonApiClientService">The Pokémon Api Client Service.</param>
[Route("api/[controller]")]
[ApiController]
public class PokemonController(IPokemonApiClientService pokemonApiClientService) : ControllerBase
{
    private const int MaximumPageSize = 100;

    private readonly IPokemonApiClientService _pokemonApiClientService = pokemonApiClientService
        ?? throw new ArgumentNullException(nameof(pokemonApiClientService));

    /// <summary>
    /// Get a paginated list of Pokémon summaries.
    /// </summary>
    /// <param name="limit">Number of results to return per page.</param>
    /// <param name="offset">The initial index from which to return the results.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The paginated list of Pokémon summaries.</returns>
    [HttpGet]
    public async Task<IActionResult> GetPokemon([FromQuery] int limit = 50, [FromQuery] int offset = 0, CancellationToken cancellationToken = default)
    {
        if (limit < 1 || limit > MaximumPageSize || offset < 0)
        {
            return BadRequest($"Limit must be between 1 and {MaximumPageSize} and offset must be greater than or equal to 0.");
        }

        var paginatedPokemonSummaryList = await _pokemonApiClientService.GetPokemon(limit, offset, cancellationToken);

        if (paginatedPokemonSummaryList is null)
        {
            return NotFound();
        }

        return Ok(paginatedPokemonSummaryList);
    }

    /// <summary>
    /// Get a Pokémon by id or friendly name.
    /// </summary>
    /// <param name="id">The id or friendly name.</param>
    /// <param name="cancellationToken">The request cancellation token.</param>
    /// <returns>The Pokémon detail, if found.</returns>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetPokemon(string id, CancellationToken cancellationToken = default)
    {
        var pokemon = await _pokemonApiClientService.GetPokemon(id, cancellationToken);

        if (pokemon is null)
        {
            return NotFound();
        }

        return Ok(pokemon);
    }
}
