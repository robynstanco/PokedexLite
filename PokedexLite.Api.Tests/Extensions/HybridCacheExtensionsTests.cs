using System.Buffers;
using System.Text.Json;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PokedexLite.Api.Extensions;
using PokeSharp.Client;
using PokeSharp.Model;

namespace PokedexLite.Api.Tests.Extensions;

[TestClass]
public class HybridCacheExtensionsTests
{
    [TestMethod]
    public void AddCustomHybridCacheRegistersCacheAndFiveMinuteExpirations()
    {
        // Arrange
        var services = new ServiceCollection().AddLogging();
        _ = new HostConfiguration(services);

        // Act
        var returnedServices = services.AddCustomHybridCache();
        using var serviceProvider = services.BuildServiceProvider();
        var options = serviceProvider.GetRequiredService<IOptions<HybridCacheOptions>>().Value.DefaultEntryOptions;
        
        // Assert
        Assert.AreSame(services, returnedServices);
        Assert.IsNotNull(serviceProvider.GetRequiredService<HybridCache>());
        Assert.IsNotNull(options);
        Assert.AreEqual(TimeSpan.FromMinutes(5), options.Expiration);
        Assert.AreEqual(TimeSpan.FromMinutes(5), options.LocalCacheExpiration);
    }

    [TestMethod]
    public void AddCustomHybridCacheRegistersPokemonModelSerializers()
    {
        // Arrange
        var services = new ServiceCollection().AddLogging();
        _ = new HostConfiguration(services);

        // Act
        services.AddCustomHybridCache();
        using var serviceProvider = services.BuildServiceProvider();

        // Assert
        Assert.IsNotNull(serviceProvider.GetRequiredService<IHybridCacheSerializer<PokemonDetail>>());
        Assert.IsNotNull(serviceProvider.GetRequiredService<IHybridCacheSerializer<PaginatedPokemonSummaryList>>());
    }

    [TestMethod]
    public void PokemonDetailSerializerRoundTripsPokemonDetail()
    {
        // Arrange
        var services = new ServiceCollection().AddLogging();
        _ = new HostConfiguration(services);
        services.AddCustomHybridCache();
        using var serviceProvider = services.BuildServiceProvider();
        var serializer = serviceProvider.GetRequiredService<IHybridCacheSerializer<PokemonDetail>>();
        var expected = CreatePokemonDetail();
        var buffer = new ArrayBufferWriter<byte>();

        // Act
        serializer.Serialize(expected, buffer);
        var result = serializer.Deserialize(new ReadOnlySequence<byte>(buffer.WrittenMemory));

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(result));
    }

    [TestMethod]
    public void PaginatedPokemonSummaryListSerializerRoundTripsList()
    {
        // Arrange
        var services = new ServiceCollection().AddLogging();
        _ = new HostConfiguration(services);
        services.AddCustomHybridCache();
        using var serviceProvider = services.BuildServiceProvider();
        var serializer = serviceProvider.GetRequiredService<IHybridCacheSerializer<PaginatedPokemonSummaryList>>();
        var expected = new PaginatedPokemonSummaryList(
            1302, [new PokemonSummary("pikachu", "pokemon-url")], "next-url", "previous-url");
        var buffer = new ArrayBufferWriter<byte>();

        // Act
        serializer.Serialize(expected, buffer);
        var result = serializer.Deserialize(new ReadOnlySequence<byte>(buffer.WrittenMemory));

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(result));
    }

    private static PokemonDetail CreatePokemonDetail() => new(
        25, "pikachu", [new PokemonAbility(1, new AbilitySummary("static", "ability-url"), true)],
        [], [], [], [], "encounters-url", [], new PokemonSpeciesSummary("pikachu", "species-url"),
        new PokemonSprites(frontDefault: "front-url",
            other: new PokemonSpritesOther(officialArtwork: new PokemonSpritesOtherOfficialArtwork("art-url", "shiny-art-url")),
            versions: new Dictionary<string, Dictionary<string, object>>
            {
                ["generation-i"] = new() { ["red-blue"] = new Dictionary<string, string> { ["front_default"] = "classic-url" } }
            }),
        new PokemonCries("latest-url", "legacy-url"), [], [], [], [], 112, 4, true, 35, 60);
}
