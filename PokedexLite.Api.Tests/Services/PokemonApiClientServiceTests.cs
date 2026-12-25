using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using PokedexLite.Api.Services.Implementations;
using PokeSharp.Api;
using PokeSharp.Model;

namespace PokedexLite.Api.Tests.Services;

[TestClass]
public class PokemonApiClientServiceTests
{
    private readonly Mock<IPokemonApi> _pokemonApiMock = new();
    private readonly Mock<IMemoryCache> _cacheMock = new();
    private readonly Mock<ICacheEntry> _cacheEntryMock = new();
    private readonly Mock<ILogger<PokemonApiClientService>> _loggerMock = new();
    private readonly Mock<IPokemonRetrieveApiResponse> _pokemonRetrieveApiResponseMock = new();
    private readonly Mock<IPokemonListApiResponse> _pokemonListApiResponseMock = new();

    private PokemonApiClientService? _pokemonApiClientService;

    [TestMethod]
    public void ConstructorThrowsWhenLoggerIsNull()
    {
        //Assert 
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new PokemonApiClientService(_pokemonApiMock.Object, _cacheMock.Object, null!));
    }

    [TestMethod]
    public void ConstructorThrowsWhenApiClientIsNull()
    {
        //Assert 
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new PokemonApiClientService(null!, _cacheMock.Object, _loggerMock.Object));
    }

    [TestMethod]
    public void ConstructorThrowsWhenCacheIsNull()
    {
        //Assert 
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new PokemonApiClientService(_pokemonApiMock.Object, null!, _loggerMock.Object));
    }

    [TestMethod]
    public async Task GetPokemonLogsAndCallsClient()
    {
        // Arrange
        SetupCacheMiss();
        var searchId = "someSearchId";
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        var expectedPokemonDetail = new PokemonDetail(
            1, searchId,
            [], [], [], [], [],
            "", [], null!, null!, null!,
            [], [], [], [],
            default, default, default, default, default);

        _pokemonRetrieveApiResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPokemonDetail);

        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync(searchId, cancellationToken))
            .ReturnsAsync(_pokemonRetrieveApiResponseMock.Object);

        _pokemonApiClientService = new PokemonApiClientService(
            _pokemonApiMock.Object,
            _cacheMock.Object,
            _loggerMock.Object);

        // Act
        var pokemonDetail = await _pokemonApiClientService.GetPokemon(searchId, cancellationToken);

        // Assert
        Assert.AreEqual(expectedPokemonDetail, pokemonDetail);
        _cacheEntryMock.VerifySet(entry => entry.Size = 10, Times.Once);

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: someSearchId");

        VerifyLog(LogLevel.Information, "Retrieved Pokémon detail for id: someSearchId");

        _loggerMock.VerifyNoOtherCalls();

        _pokemonApiMock
            .Verify(api => api.PokemonRetrieveOrDefaultAsync(searchId, cancellationToken),
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonReturnsNullWhenNotFound()
    {
        // Arrange
        SetupCacheMiss();
        var searchId = "nonExistentId";

        _pokemonRetrieveApiResponseMock
            .Setup(response => response.Ok())
            .Returns((PokemonDetail?)null);

        _pokemonApiMock
            .Setup(api => api.PokemonRetrieveOrDefaultAsync(searchId))
            .ReturnsAsync(_pokemonRetrieveApiResponseMock.Object);

        _pokemonApiClientService = new PokemonApiClientService(
            _pokemonApiMock.Object,
            _cacheMock.Object,
            _loggerMock.Object);

        // Act
        var pokemonDetail = await _pokemonApiClientService.GetPokemon(searchId);

        // Assert
        Assert.IsNull(pokemonDetail);

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: nonExistentId");

        VerifyLog(LogLevel.Warning, "Pokémon detail not found for id: nonExistentId");

        _loggerMock.VerifyNoOtherCalls();

        _pokemonApiMock
            .Verify(api => api.PokemonRetrieveOrDefaultAsync(searchId), 
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonReturnsCachedValueWhenAvailable()
    {
        // Arrange
        var searchId = "cachedId";
        var expectedPokemonDetail = new PokemonDetail(
            1, searchId,
            [], [], [], [], [],
            "", [], null!, null!, null!,
            [], [], [], [],
            default, default, default, default, default);

        _pokemonRetrieveApiResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPokemonDetail);

        object? cachedResponse = _pokemonRetrieveApiResponseMock.Object;

        _cacheMock
            .Setup(cache => cache.TryGetValue($"pokemon:{searchId}", out cachedResponse))
            .Returns(true);

        _pokemonApiClientService = new PokemonApiClientService(
            _pokemonApiMock.Object,
            _cacheMock.Object,
            _loggerMock.Object);

        // Act
        var pokemonDetail = await _pokemonApiClientService.GetPokemon(searchId);

        // Assert
        Assert.AreEqual(expectedPokemonDetail, pokemonDetail);

        VerifyLog(LogLevel.Information, "Getting Pokémon detail for id: cachedId");

        VerifyLog(LogLevel.Information, "Retrieved Pokémon detail for id: cachedId");

        _loggerMock.VerifyNoOtherCalls();

        _cacheMock
            .Verify(cache => cache.TryGetValue($"pokemon:{searchId}", out It.Ref<object?>.IsAny), 
            Times.Once);

        _cacheMock.VerifyNoOtherCalls();

        _pokemonApiMock.Verify(api => api.PokemonRetrieveOrDefaultAsync(It.IsAny<string>()),
            Times.Never);
    }

    [TestMethod]
    public async Task GetPokemonListLogsAndCallsClient()
    {
        // Arrange
        SetupCacheMiss();
        var limit = 20;
        var offset = 40;
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        var expectedPokemonList = new PaginatedPokemonSummaryList(limit, [], default, default);

        _pokemonListApiResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPokemonList);

        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(limit, offset, default, cancellationToken))
            .ReturnsAsync(_pokemonListApiResponseMock.Object);

        _pokemonApiClientService = new PokemonApiClientService(
            _pokemonApiMock.Object,
            _cacheMock.Object,
            _loggerMock.Object);

        // Act
        var pokemonList = await _pokemonApiClientService.GetPokemon(limit, offset, cancellationToken);

        // Assert
        Assert.AreSame(expectedPokemonList, pokemonList);
        _cacheEntryMock.VerifySet(entry => entry.Size = limit, Times.Once);

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit: 20 and offset: 40");

        VerifyLog(LogLevel.Information, "Retrieved Pokémon list with limit: 20 and offset: 40");

        _loggerMock.VerifyNoOtherCalls();

        _pokemonApiMock
            .Verify(api => api.PokemonListOrDefaultAsync(limit, offset, default, cancellationToken),
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonListReturnsNullWhenNotFound()
    {
        // Arrange
        SetupCacheMiss();
        var limit = 20;
        var offset = 40;

        _pokemonListApiResponseMock
            .Setup(response => response.Ok())
            .Returns((PaginatedPokemonSummaryList?)null);

        _pokemonApiMock
            .Setup(api => api.PokemonListOrDefaultAsync(limit, offset))
            .ReturnsAsync(_pokemonListApiResponseMock.Object);

        _pokemonApiClientService = new PokemonApiClientService(
            _pokemonApiMock.Object,
            _cacheMock.Object,
            _loggerMock.Object);

        // Act
        var pokemonList = await _pokemonApiClientService.GetPokemon(limit, offset);

        // Assert
        Assert.IsNull(pokemonList);

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit: 20 and offset: 40");

        VerifyLog(LogLevel.Warning, "Pokémon list not found with limit: 20 and offset: 40");

        _loggerMock.VerifyNoOtherCalls();

        _pokemonApiMock
            .Verify(api => api.PokemonListOrDefaultAsync(limit, offset),
            Times.Once);

        _pokemonApiMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonListReturnsCachedValueWhenAvailable()
    {
        // Arrange
        var limit = 20;
        var offset = 40;
        var expectedPokemonList = new PaginatedPokemonSummaryList(limit, [], default, default);

        _pokemonListApiResponseMock
            .Setup(response => response.Ok())
            .Returns(expectedPokemonList);

        object? cachedResponse = _pokemonListApiResponseMock.Object;

        _cacheMock
            .Setup(cache => cache.TryGetValue($"pokemon:list:{limit}:{offset}", out cachedResponse))
            .Returns(true);

        _pokemonApiClientService = new PokemonApiClientService(
            _pokemonApiMock.Object,
            _cacheMock.Object,
            _loggerMock.Object);

        // Act
        var pokemonList = await _pokemonApiClientService.GetPokemon(limit, offset);

        // Assert
        Assert.AreSame(expectedPokemonList, pokemonList);

        VerifyLog(LogLevel.Information, "Getting Pokémon list with limit: 20 and offset: 40");

        VerifyLog(LogLevel.Information, "Retrieved Pokémon list with limit: 20 and offset: 40");

        _loggerMock.VerifyNoOtherCalls();

        _cacheMock
            .Verify(cache => cache.TryGetValue($"pokemon:list:{limit}:{offset}", out It.Ref<object?>.IsAny),
            Times.Once);

        _cacheMock.VerifyNoOtherCalls();

        _pokemonApiMock.Verify(api => api.PokemonListOrDefaultAsync(limit, offset),
            Times.Never);
    }

    private void SetupCacheMiss()
    {
        _cacheMock
            .Setup(cache => cache.TryGetValue(It.IsAny<object>(), out It.Ref<object?>.IsAny))
            .Returns(false);

        _cacheMock
            .Setup(cache => cache.CreateEntry(It.IsAny<object>()))
            .Returns(_cacheEntryMock.Object);
    }

    private void VerifyLog(LogLevel logLevel, string log)
    {
        _loggerMock
            .Verify(x => x.Log(logLevel, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v!.ToString()!.Contains(log)),
            It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
