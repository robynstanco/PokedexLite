using PokeSharp.Model;

namespace PokedexLite.Api.Services.Interfaces;

/// <summary>
/// The Pokémon Api Client Service Interface.
/// </summary>
public interface IPokemonApiClientService
{
    /// <summary>
    /// Get a paginated list of Pokémon summaries.
    /// Caching is used to reduce the number of calls to the Pokémon Api.
    /// </summary>
    /// <param name="limit">Number of results to return per page.</param>
    /// <param name="offset">The initial index from which to return the results.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The paginated list of Pokémon summaries.</returns>
    Task<PaginatedPokemonSummaryList?> GetPokemon(int limit, int offset, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the Pokémon detail by its id (or friendly name).
    /// Caching is used to reduce the number of calls to the Pokémon Api.
    /// </summary>
    /// <param name="id">The id (or friendly name) of the Pokémon.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The requested Pokémon detail, if any.</returns>
    Task<PokemonDetail?> GetPokemon(string id, CancellationToken cancellationToken = default);
}
