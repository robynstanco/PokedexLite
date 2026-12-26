using System.Buffers;
using System.Text.Json;
using Microsoft.Extensions.Caching.Hybrid;
using PokeSharp.Client;
using PokeSharp.Model;

namespace PokedexLite.Api.Extensions;

/// <summary>
/// The custom hybrid cache extensions for PokéSharp data.
/// </summary>
public static class HybridCacheExtensions
{
    /// <summary>
    /// Add the hybrid cache services to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the hybrid cache services to.</param>
    /// <returns>The updated service collection.</returns>
    public static IServiceCollection AddCustomHybridCache(this IServiceCollection services)
    {
        services.AddHybridCache(options =>
        {
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = TimeSpan.FromMinutes(5),
                LocalCacheExpiration = TimeSpan.FromMinutes(5)
            };
        })
        .AddSerializer<PokemonDetail, HybridCacheSerializer<PokemonDetail>>()
        .AddSerializer<PaginatedPokemonSummaryList, HybridCacheSerializer<PaginatedPokemonSummaryList>>();

        // Additional serializers can be chained here for other PokeSharp data types as needed.

        return services;
    }

    /// <summary>
    /// The custom hybrid cache serializer for PokéSharp data types.
    /// </summary>
    /// <typeparam name="T">The type of the data to serialize.</typeparam>
    /// <param name="optionsProvider">The JSON serializer options provider.</param>
    private sealed class HybridCacheSerializer<T>(JsonSerializerOptionsProvider optionsProvider) : IHybridCacheSerializer<T>
    {
        /// <inheritdoc/>
        public T Deserialize(ReadOnlySequence<byte> source)
        {
            var reader = new Utf8JsonReader(source);
            return JsonSerializer.Deserialize<T>(ref reader, optionsProvider.Options)!;
        }

        /// <inheritdoc/>
        public void Serialize(T value, IBufferWriter<byte> target)
        {
            using var writer = new Utf8JsonWriter(target);
            JsonSerializer.Serialize(writer, value, optionsProvider.Options);
        }
    }
}
