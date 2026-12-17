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
    private readonly IPokemonApiClientService _pokemonApiClientService = 
        pokemonApiClientService ?? throw new ArgumentNullException(nameof(pokemonApiClientService));

    /// <summary>
    /// Get a Pokémon by id or friendly name.
    /// </summary>
    /// <param name="id">The id or friendly name.</param>
    /// <returns>The Pokémon detail, if found.</returns>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetPokemon(string id)
    {
        var pokemon = await _pokemonApiClientService.GetPokemon(id);

        if (pokemon is null)
        {
            return NotFound();
        }

        return Ok(pokemon);
    }
}
