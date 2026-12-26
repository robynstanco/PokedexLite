using System.Buffers;
using System.Text.Json;
using Microsoft.Extensions.Caching.Hybrid;
using PokeSharp.Client;
using PokeSharp.Model;

namespace PokedexLite.Api.Services;

/// <summary>Registers the cache used for Pokémon data.</summary>
public static class PokemonCacheExtensions
{
    /// <summary>Adds HybridCache with PokeSharp's model serializers.</summary>
    public static IServiceCollection AddPokemonCache(this IServiceCollection services)
    {
        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(5)
            };
        })
        .AddSerializer<PokemonDetail, PokemonCacheSerializer<PokemonDetail>>()
        .AddSerializer<PaginatedPokemonSummaryList, PokemonCacheSerializer<PaginatedPokemonSummaryList>>();

        return services;
    }

    private sealed class PokemonCacheSerializer<T>(JsonSerializerOptionsProvider optionsProvider) : IHybridCacheSerializer<T>
    {
        public T Deserialize(ReadOnlySequence<byte> source)
        {
            var reader = new Utf8JsonReader(source);
            return JsonSerializer.Deserialize<T>(ref reader, optionsProvider.Options)!;
        }

        public void Serialize(T value, IBufferWriter<byte> target)
        {
            using var writer = new Utf8JsonWriter(target);
            JsonSerializer.Serialize(writer, value, optionsProvider.Options);
        }
    }
}
