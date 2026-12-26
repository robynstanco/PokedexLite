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
}
