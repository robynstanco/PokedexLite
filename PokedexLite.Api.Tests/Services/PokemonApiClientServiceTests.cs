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
    public async Task GetPokemonByIdPassesCancellationTokenToApi()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);
        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;
        var apiCallStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .Returns(async (string _, CancellationToken apiCancellationToken) =>
            {
                apiCallStarted.SetResult();
                await Task.Delay(TimeSpan.FromSeconds(2), apiCancellationToken);
                return _detailResponseMock.Object;
            });

        // Act
        var request = service.GetPokemon("pikachu", cancellationToken);
        await apiCallStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellation.Cancel();

        // Assert
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => request);
        _pokemonApiMock.Verify(
            api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByPagePassesCancellationTokenToApi()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);
        using var cancellation = new CancellationTokenSource();
        var cancellationToken = cancellation.Token;

        var apiCallStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var apiCancellationToken = CancellationToken.None;
        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .Callback(new InvocationAction(invocation =>
                apiCancellationToken = invocation.Arguments[^1] is CancellationToken token ? token : default))
            .Returns(async () =>
            {
                apiCallStarted.SetResult();
                await Task.Delay(TimeSpan.FromSeconds(2), apiCancellationToken);
                return _listResponseMock.Object;
            });

        // Act
        var request = service.GetPokemon(20, 0, cancellationToken);
        await apiCallStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cancellation.Cancel();

        // Assert
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => request);
        _pokemonApiMock.Verify(
            api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByIdUsesSeparateCacheEntriesForDifferentIds()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);
        _detailResponseMock
            .Setup(response => response.Ok())
            .Returns(CreateDetail());
        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponseMock.Object);

        // Act
        var pikachu = await service.GetPokemon("pikachu");
        var bulbasaur = await service.GetPokemon("bulbasaur");

        // Assert
        Assert.IsNotNull(pikachu);
        Assert.IsNotNull(bulbasaur);
        _pokemonApiMock.Verify(
            api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.Verify(
            api => api.PokemonRetrieveOrDefaultAsync("bulbasaur", It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonByPageUsesSeparateCacheEntriesForDifferentOffsets()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);
        _listResponseMock
            .Setup(response => response.Ok())
            .Returns(CreateList());
        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponseMock.Object);
        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 20, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponseMock.Object);

        // Act
        var firstPage = await service.GetPokemon(20, 0);
        var secondPage = await service.GetPokemon(20, 20);

        // Assert
        Assert.IsNotNull(firstPage);
        Assert.IsNotNull(secondPage);
        _pokemonApiMock.Verify(
            api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.Verify(
            api => api.PokemonListOrDefaultAsync(20, 20, default, It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.VerifyNoOtherCalls();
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
    public async Task GetPokemonByIdCachesNullApiResponses()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        _detailResponseMock
            .Setup(response => response.Ok())
            .Returns((PokemonDetail?)null);
        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponseMock.Object);

        // Act
        var firstResult = await service.GetPokemon("pikachu");
        var secondResult = await service.GetPokemon("pikachu");

        // Assert
        Assert.IsNull(firstResult);
        Assert.IsNull(secondResult);
        _pokemonApiMock.Verify(
            api => api.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.VerifyNoOtherCalls();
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
    public async Task GetPokemonByPageCachesNullApiResponses()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);

        _listResponseMock
            .Setup(response => response.Ok())
            .Returns((PaginatedPokemonSummaryList?)null);
        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponseMock.Object);

        // Act
        var firstResult = await service.GetPokemon(20, 0);
        var secondResult = await service.GetPokemon(20, 0);

        // Assert
        Assert.IsNull(firstResult);
        Assert.IsNull(secondResult);
        _pokemonApiMock.Verify(
            api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiMock.VerifyNoOtherCalls();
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
    public async Task GetPokemonByPagePropagatesApiFailureAndDoesNotCacheFailure()
    {
        // Arrange
        using var services = CreateServices();
        var service = CreateService(services);
        var expectedList = CreateList();

        _listResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedList);
        _pokemonApiMock
            .SetupSequence(api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Temporary failure"))
            .ReturnsAsync(_listResponseMock.Object);

        // Act
        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => service.GetPokemon(20, 0));
        var result = await service.GetPokemon(20, 0);

        // Assert
        Assert.AreEqual(JsonSerializer.Serialize(expectedList), JsonSerializer.Serialize(result));
        _pokemonApiMock.Verify(
            api => api.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        _pokemonApiMock.VerifyNoOtherCalls();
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

    private static PokemonDetail CreateDetail() => new(
        25, "pikachu", [new PokemonAbility(1, new AbilitySummary("static", "ability-url"), true)],
        [], [], [], [], "encounters-url", [], new PokemonSpeciesSummary("pikachu", "species-url"),
        new PokemonSprites(frontDefault: "front-url",
            other: new PokemonSpritesOther(officialArtwork: new PokemonSpritesOtherOfficialArtwork("art-url", "shiny-art-url")),
            versions: new Dictionary<string, Dictionary<string, object>>
            {
                ["generation-i"] = new() { ["red-blue"] = new Dictionary<string, string> { ["front_default"] = "classic-url" } }
            }),
        new PokemonCries("latest-url", "legacy-url"), [], [], [], [], 112, 4, true, 35, 60);

    private static PaginatedPokemonSummaryList CreateList() =>
        new(1302, [new PokemonSummary("pikachu", "pokemon-url")], "next-url", "previous-url");

    private void VerifyLog(LogLevel logLevel, string log, int times)
    {
        _loggerMock
            .Verify(x => x.Log(logLevel, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v!.ToString()!.Contains(log)),
            It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Exactly(times));
    }
}