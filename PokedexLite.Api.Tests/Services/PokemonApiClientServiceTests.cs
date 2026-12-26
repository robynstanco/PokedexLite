using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using PokedexLite.Api.Extensions;
using PokedexLite.Api.Services.Implementations;
using PokeSharp.Api;
using PokeSharp.Client;
using PokeSharp.Model;
using System.Text.Json;

namespace PokedexLite.Api.Tests.Services;

[TestClass]
public class PokemonApiClientServiceTests
{
    private readonly Mock<IPokemonApi> _pokemonApiMock = new();
    private readonly Mock<IPokemonRetrieveApiResponse> _detailResponseMock = new();
    private readonly Mock<IPokemonListApiResponse> _listResponseMock = new();
    private readonly Mock<ILogger<PokemonApiClientService>> _loggerMock = new();

    [TestMethod]
    public void ConstructorRejectsNullApiClient()
    {
        // Arrange
        using var services = CreateServices();
        var cache = services.GetRequiredService<HybridCache>();

        // Act and Assert
        Assert.ThrowsExactly<ArgumentNullException>(()
            => new PokemonApiClientService(null!, cache, _loggerMock.Object));
    }

    [TestMethod]
    public void ConstructorRejectsNullCache()
    {
        // Act and Assert
        Assert.ThrowsExactly<ArgumentNullException>(()
            => new PokemonApiClientService(_pokemonApiMock.Object, null!, _loggerMock.Object));
    }

    [TestMethod]
    public void ConstructorRejectsNullLogger()
    {
        // Arrange
        using var services = CreateServices();
        var cache = services.GetRequiredService<HybridCache>();

        // Act and Assert
        Assert.ThrowsExactly<ArgumentNullException>(()
            => new PokemonApiClientService(_pokemonApiMock.Object, cache, null!));
    }

    [TestMethod]
    public async Task GetPokemonByIdLogsAndReturnsDetailAndUsesCache()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        var expectedPokemonDetail = CreateDetail();

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        _detailResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPokemonDetail);

        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponseMock.Object);

        // Act
        var first = await service.GetPokemon("pikachu", cancellationToken);
        var second = await service.GetPokemon("pikachu", cancellationToken);

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(expectedPokemonDetail), JsonSerializer.Serialize(first));
        Assert.AreEqual(JsonSerializer.Serialize(expectedPokemonDetail), JsonSerializer.Serialize(second));

        _pokemonApiMock
            .Verify(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()), 
            Times.Once); // No second call to the Api should be made due to caching

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: pikachu.", 2);

        VerifyLog(LogLevel.Information, "Retrieved Pokémon detail for id: pikachu.", 2);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByPageLogsAndReturnsListAndUsesCache()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        var expectedPaginatedList = CreateList();

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        _listResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPaginatedList);

        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponseMock.Object);

        // Act
        var first = await service.GetPokemon(20, 0, cancellationToken);
        var second = await service.GetPokemon(20, 0, cancellationToken);

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(expectedPaginatedList), JsonSerializer.Serialize(first));
        Assert.AreEqual(JsonSerializer.Serialize(expectedPaginatedList), JsonSerializer.Serialize(second));

        _pokemonApiMock
            .Verify(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()), 
            Times.Once); // No second call to the Api should be made due to caching

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit 20 and offset 0.", 2);

        VerifyLog(LogLevel.Information, "Retrieved Pokémon list with limit 20 and offset 0.", 2);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByIdCachesEachPokemonDetailById()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        var pikachu = CreateDetail("pikachu");
        var mew = CreateDetail("mew");

        var pikachuResponseMock = new Mock<IPokemonRetrieveApiResponse>();
        var mewResponseMock = new Mock<IPokemonRetrieveApiResponse>();

        pikachuResponseMock
            .Setup(response => response.Ok())
            .Returns(pikachu);

        mewResponseMock
            .Setup(response => response.Ok())
            .Returns(mew);

        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .ReturnsAsync(pikachuResponseMock.Object);

        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync("mew", It.IsAny<CancellationToken>()))
            .ReturnsAsync(mewResponseMock.Object);

        // Act
        var first = await service.GetPokemon("pikachu", cancellationToken);
        var second = await service.GetPokemon("mew", cancellationToken);

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(pikachu), JsonSerializer.Serialize(first));
        Assert.AreEqual(JsonSerializer.Serialize(mew), JsonSerializer.Serialize(second));

        _pokemonApiMock
            .Verify(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()),
            Times.Once);

        _pokemonApiMock
            .Verify(api => api.PokemonRetrieveOrDefaultAsync("mew", It.IsAny<CancellationToken>()),
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: pikachu.", 1);
        VerifyLog(LogLevel.Information, "Retrieved Pokémon detail for id: pikachu.", 1);
        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: mew.", 1);
        VerifyLog(LogLevel.Information, "Retrieved Pokémon detail for id: mew.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByIdLogsAndReturnsNullWhenApiResponseHasNoDetail()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        _detailResponseMock
            .Setup(response => response.Ok())
            .Returns((PokemonDetail?)null);

        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponseMock.Object);

        // Act
        var result = await service.GetPokemon("missing", cancellationToken);

        // Assert
        Assert.IsNull(result);

        _pokemonApiMock
            .Verify(api => api.PokemonRetrieveOrDefaultAsync("missing", It.IsAny<CancellationToken>()), 
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: missing.", 1);

        VerifyLog(LogLevel.Warning, "Pokémon detail not found for id: missing.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByPageCachesEachPaginationCombinationSeparately()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        var firstPage = CreateList(20);
        var secondPage = CreateList(40);

        var firstResponseMock = new Mock<IPokemonListApiResponse>();
        var secondResponseMock = new Mock<IPokemonListApiResponse>();

        firstResponseMock
            .Setup(response => response.Ok())
            .Returns(firstPage);
        secondResponseMock
            .Setup(response => response.Ok())
            .Returns(secondPage);

        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(firstResponseMock.Object);

        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 40, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(secondResponseMock.Object);

        // Act
        var first = await service.GetPokemon(20, 0, cancellationToken);
        var second = await service.GetPokemon(20, 40, cancellationToken);

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(firstPage), JsonSerializer.Serialize(first));
        Assert.AreEqual(JsonSerializer.Serialize(secondPage), JsonSerializer.Serialize(second));

        _pokemonApiMock
            .Verify(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()),
            Times.Once);

        _pokemonApiMock
            .Verify(api => api.PokemonListOrDefaultAsync(20, 40, default, It.IsAny<CancellationToken>()),
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit 20 and offset 0.", 1);
        VerifyLog(LogLevel.Information, "Retrieved Pokémon list with limit 20 and offset 0.", 1);
        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit 20 and offset 40.", 1);
        VerifyLog(LogLevel.Information, "Retrieved Pokémon list with limit 20 and offset 40.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByPageReturnsNullWhenApiResponseHasNoList()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        _listResponseMock
            .Setup(response => response.Ok())
            .Returns((PaginatedPokemonSummaryList?)null);

        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponseMock.Object);

        // Act
        var result = await service.GetPokemon(20, 0, cancellationToken);

        // Assert
        Assert.IsNull(result);

        _pokemonApiMock
            .Verify(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()), 
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit 20 and offset 0.", 1);

        VerifyLog(LogLevel.Warning, "Pokémon list not found with limit 20 and offset 0.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByPageLogsAndPropagatesApiFailureAndDoesNotCacheFailure()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        var expectedPaginatedList = CreateList();

        _listResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPaginatedList);

        _pokemonApiMock
            .SetupSequence(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Temporary failure"))
            .ReturnsAsync(_listResponseMock.Object);

        // Act
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => service.GetPokemon(20, 0, cancellationToken));
        var result = await service.GetPokemon(20, 0, cancellationToken);

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(expectedPaginatedList), JsonSerializer.Serialize(result));

        _pokemonApiMock
            .Verify(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()),
            Times.Exactly(2));

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit 20 and offset 0.", 2);
        VerifyLog(LogLevel.Information, "Retrieved Pokémon list with limit 20 and offset 0.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByIdLogsAndPropagatesApiFailureAndDoesNotCacheFailure()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        var expectedPokemonDetail = CreateDetail();

        _detailResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPokemonDetail);

        _pokemonApiMock
            .SetupSequence(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Temporary failure"))
            .ReturnsAsync(_detailResponseMock.Object);

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => service.GetPokemon("pikachu", cancellationToken));

        // Act
        var result = await service.GetPokemon("pikachu", cancellationToken);

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(expectedPokemonDetail), JsonSerializer.Serialize(result));

        _pokemonApiMock
            .Verify(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()), 
            Times.Exactly(2)); // One failed call and one successful call

        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: pikachu.", 2);

        VerifyLog(LogLevel.Information, "Retrieved Pokémon detail for id: pikachu.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByIdThrowsWhenCancellationIsRequested()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
            service.GetPokemon("pikachu", cancellation.Token));

        // Assert
        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: pikachu.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByPageThrowsWhenCancellationIsRequested()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
            service.GetPokemon(20, 0, cancellation.Token));

        // Assert
        _pokemonApiMock.VerifyNoOtherCalls();

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit 20 and offset 0.", 1);

        _loggerMock.VerifyNoOtherCalls();
    }

    private PokemonApiClientService CreateService(ServiceProvider services) =>
        new(_pokemonApiMock.Object, services.GetRequiredService<HybridCache>(), _loggerMock.Object);

    private static ServiceProvider CreateServices(IDistributedCache? distributedCache = null)
    {
        var services = new ServiceCollection().AddLogging();

        if (distributedCache is not null)
        {
            services.AddSingleton(distributedCache);
        }

        _ = new HostConfiguration(services);
        services.AddCustomHybridCache();

        return services.BuildServiceProvider();
    }

    private static PokemonDetail CreateDetail(string name = "pikachu") => new(
        25, name, [new PokemonAbility(1, new AbilitySummary("static", "ability-url"), true)],
        [], [], [], [], "encounters-url", [], new PokemonSpeciesSummary("pikachu", "species-url"),
        new PokemonSprites(frontDefault: "front-url",
            other: new PokemonSpritesOther(officialArtwork: new PokemonSpritesOtherOfficialArtwork("art-url", "shiny-art-url")),
            versions: new Dictionary<string, Dictionary<string, object>>
            {
                ["generation-i"] = new() { ["red-blue"] = new Dictionary<string, string> { ["front_default"] = "classic-url" } }
            }),
        new PokemonCries("latest-url", "legacy-url"), [], [], [], [], 112, 4, true, 35, 60);

    private static PaginatedPokemonSummaryList CreateList(int count = 1302) =>
        new(count, [new PokemonSummary("pikachu", "pokemon-url")], "next-url", "previous-url");

    private void VerifyLog(LogLevel logLevel, string log, int times)
    {
        _loggerMock
            .Verify(x => x.Log(logLevel, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v!.ToString()!.Contains(log)),
            It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Exactly(times));
    }
}