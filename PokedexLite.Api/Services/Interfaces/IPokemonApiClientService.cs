using PokeSharp.Model;

namespace PokedexLite.Api.Services.Interfaces;

/// <summary>
/// The Pokémon Api Client Service Interface.
/// </summary>
public interface IPokemonApiClientService
{
    /// <summary>
    /// Get the Pokémon detail by its id (or friendly name).
    /// Caching is used to reduce the number of calls to the Pokémon Api.
    /// </summary>
    /// <param name="id">The id (or friendly name) of the Pokémon.</param>
    /// <returns>The requested Pokémon detail, if any.</returns>
    Task<PokemonDetail?> GetPokemon(string id);
}
