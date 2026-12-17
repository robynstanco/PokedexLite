using PokedexLite.Api.Services.Interfaces;
using PokeSharp.Api;
using PokeSharp.Model;

namespace PokedexLite.Api.Services.Implementations;

public class PokemonApiClientService(IPokemonApi pokemonApi,
    ILogger<PokemonApiClientService> logger) : IPokemonApiClientService
{
    public IPokemonApi _pokemonApi = pokemonApi
        ?? throw new ArgumentNullException(nameof(pokemonApi));

    public ILogger<PokemonApiClientService> _logger = logger
        ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc/>
    public async Task<PokemonDetail?> GetPokemon(string id)
    {
        _logger.LogInformation("Getting Pokémon detail for id: {id}", id);

        var pokemonApiResult = await _pokemonApi.PokemonRetrieveOrDefaultAsync(id);

        var pokemonDetail = pokemonApiResult?.Ok();
        
        if(pokemonDetail is null)
        {
            _logger.LogWarning("Pokémon detail not found for id: {id}", id);

            return null;
        }

        _logger.LogInformation("Retrieved Pokémon detail for id: {id}", id);

        return pokemonDetail;
    }
}
