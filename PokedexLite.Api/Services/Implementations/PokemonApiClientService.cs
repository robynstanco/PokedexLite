using Microsoft.Extensions.Caching.Memory;
using PokedexLite.Api.Services.Interfaces;
using PokeSharp.Api;
using PokeSharp.Model;

namespace PokedexLite.Api.Services.Implementations;

/// <summary> 
/// The Pokémon Api Client Service Implementation.
/// </summary>
/// <param name="pokemonApi">The Pokémon Api client.</param>
/// <param name="logger">The logger.</param>
public class PokemonApiClientService(IPokemonApi pokemonApi, 
    IMemoryCache cache, ILogger<PokemonApiClientService> logger) : IPokemonApiClientService
{
    private const int PokemonDetailCacheSize = 10;

    private readonly IPokemonApi _pokemonApi = pokemonApi
        ?? throw new ArgumentNullException(nameof(pokemonApi));

    private readonly IMemoryCache _cache = cache
        ?? throw new ArgumentNullException(nameof(cache));

    private readonly ILogger<PokemonApiClientService> _logger = logger
        ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc/>
    public async Task<PaginatedPokemonSummaryList?> GetPokemon(int limit, int offset, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogInformation("Getting Pokémon list with limit: {limit} and offset: {offset}", 
            limit, offset);

        var cacheKey = $"pokemon:list:{limit}:{offset}";

        var pokemonListApiResponse = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry = SetCacheOptions(entry, Math.Max(1, limit));

            return await _pokemonApi.PokemonListOrDefaultAsync(limit, offset, cancellationToken: cancellationToken);
        });

        var paginatedPokemonSummaryList = pokemonListApiResponse?.Ok();

        if (paginatedPokemonSummaryList is null)
        {
            _logger.LogWarning("Pokémon list not found with limit: {limit} and offset: {offset}",
                limit, offset);

            return null;
        }

        _logger.LogInformation("Retrieved Pokémon list with limit: {limit} and offset: {offset}", 
            limit, offset);

        return paginatedPokemonSummaryList;
    }

    /// <inheritdoc/>
    public async Task<PokemonDetail?> GetPokemon(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogInformation("Getting Pokémon detail for id: {id}", id);

        var cacheKey = $"pokemon:{id}";

        var pokemonApiResponse = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry = SetCacheOptions(entry, PokemonDetailCacheSize);

            return await _pokemonApi.PokemonRetrieveOrDefaultAsync(id, cancellationToken);
        });

        var pokemonDetail = pokemonApiResponse?.Ok();
        
        if(pokemonDetail is null)
        {
            _logger.LogWarning("Pokémon detail not found for id: {id}", id);

            return null;
        }

        _logger.LogInformation("Retrieved Pokémon detail for id: {id}", id);

        return pokemonDetail;
    }

    private static ICacheEntry SetCacheOptions(ICacheEntry entry, int size)
    {
        entry.SetSlidingExpiration(TimeSpan.FromSeconds(30))
             .SetAbsoluteExpiration(TimeSpan.FromMinutes(5))
             .SetPriority(CacheItemPriority.High)
             .SetSize(size);

        return entry;
    }
}
