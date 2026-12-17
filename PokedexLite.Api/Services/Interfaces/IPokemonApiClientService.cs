using PokeSharp.Model;

namespace PokedexLite.Api.Services.Interfaces;

/// <summary>
/// The Pokemon Api Client Service Interface.
/// </summary>
public interface IPokemonApiClientService
{
    /// <summary>
    /// Get the Pokémon detail by its id (or friendly name).
    /// </summary>
    /// <param name="id">The id (or friendly name) of the Pokémon.</param>
    /// <returns>The requested Pokémon detail, if any.</returns>
    Task<PokemonDetail?> GetPokemon(string id);
}
