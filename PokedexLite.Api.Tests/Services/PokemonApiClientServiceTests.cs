using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using PokedexLite.Api.Services;
using PokedexLite.Api.Services.Implementations;
using PokeSharp.Api;
using PokeSharp.Client;
using PokeSharp.Model;
using System.Text.Json;

namespace PokedexLite.Api.Tests.Services;

[TestClass]
public class PokemonApiClientServiceTests
{
    private readonly Mock<IPokemonApi> _api = new();
    private readonly Mock<ILogger<PokemonApiClientService>> _logger = new();
    private readonly Mock<IPokemonRetrieveApiResponse> _detailResponse = new();
    private readonly Mock<IPokemonListApiResponse> _listResponse = new();

    [TestMethod]
    public void ConstructorRejectsNullDependencies()
    {
        using var services = CreateServices();
        var cache = services.GetRequiredService<HybridCache>();
        Assert.ThrowsExactly<ArgumentNullException>(() => new PokemonApiClientService(null!, cache, _logger.Object));
        Assert.ThrowsExactly<ArgumentNullException>(() => new PokemonApiClientService(_api.Object, null!, _logger.Object));
        Assert.ThrowsExactly<ArgumentNullException>(() => new PokemonApiClientService(_api.Object, cache, null!));
    }

    [TestMethod]
    public void CacheEntriesExpireAfterFiveMinutes()
    {
        using var services = CreateServices();
        var options = services.GetRequiredService<IOptions<HybridCacheOptions>>().Value.DefaultEntryOptions;

        Assert.IsNotNull(options);
        Assert.AreEqual(TimeSpan.FromMinutes(5), options.Expiration);
        Assert.AreEqual(TimeSpan.FromMinutes(5), options.LocalCacheExpiration);
    }

    [TestMethod]
    public async Task DetailIsCached()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        var detail = CreateDetail();
        _detailResponse.Setup(r => r.Ok()).Returns(detail);
        _api.Setup(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponse.Object);

        var first = await service.GetPokemon("pikachu");
        var second = await service.GetPokemon("pikachu");

        Assert.AreEqual(JsonSerializer.Serialize(detail), JsonSerializer.Serialize(first));
        Assert.AreEqual(JsonSerializer.Serialize(detail), JsonSerializer.Serialize(second));
        _api.Verify(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()), Times.Once);
        VerifyLog(LogLevel.Information, "Retrieved Pokémon detail for id: pikachu", Times.Exactly(2));
    }

    [TestMethod]
    public async Task ListIsCachedSeparatelyForEachPage()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        var list = CreateList();
        _listResponse.Setup(r => r.Ok()).Returns(list);
        _api.Setup(a => a.PokemonListOrDefaultAsync(It.IsAny<Option<int>>(), It.IsAny<Option<int>>(), default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponse.Object);

        var first = await service.GetPokemon(20, 0);
        var cached = await service.GetPokemon(20, 0);
        await service.GetPokemon(20, 20);
        await service.GetPokemon(10, 0);

        Assert.AreEqual(JsonSerializer.Serialize(list), JsonSerializer.Serialize(first));
        Assert.AreEqual(JsonSerializer.Serialize(list), JsonSerializer.Serialize(cached));
        _api.Verify(a => a.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(a => a.PokemonListOrDefaultAsync(20, 20, default, It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(a => a.PokemonListOrDefaultAsync(10, 0, default, It.IsAny<CancellationToken>()), Times.Once);
        VerifyLog(LogLevel.Information, "Retrieved Pokémon list with limit: 20 and offset: 0", Times.Exactly(2));
    }

    [TestMethod]
    public async Task DetailAndListKeysCannotCollide()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        _detailResponse.Setup(r => r.Ok()).Returns(CreateDetail());
        _listResponse.Setup(r => r.Ok()).Returns(CreateList());
        _api.Setup(a => a.PokemonRetrieveOrDefaultAsync("list:20:0", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponse.Object);
        _api.Setup(a => a.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponse.Object);

        Assert.IsNotNull(await service.GetPokemon("list:20:0"));
        Assert.IsNotNull(await service.GetPokemon(20, 0));
        Assert.IsNotNull(await service.GetPokemon("list:20:0"));
        _api.Verify(a => a.PokemonRetrieveOrDefaultAsync("list:20:0", It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(a => a.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task MissingResultsReturnNull()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        _detailResponse.Setup(r => r.Ok()).Returns((PokemonDetail?)null);
        _listResponse.Setup(r => r.Ok()).Returns((PaginatedPokemonSummaryList?)null);
        _api.Setup(a => a.PokemonRetrieveOrDefaultAsync("missing", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponse.Object);
        _api.Setup(a => a.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponse.Object);

        Assert.IsNull(await service.GetPokemon("missing"));
        Assert.IsNull(await service.GetPokemon(20, 0));
        Assert.IsNull(await service.GetPokemon("missing"));
        Assert.IsNull(await service.GetPokemon(20, 0));
        _api.Verify(a => a.PokemonRetrieveOrDefaultAsync("missing", It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(a => a.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()), Times.Once);
        VerifyLog(LogLevel.Warning, "Pokémon detail not found for id: missing", Times.Exactly(2));
        VerifyLog(LogLevel.Warning, "Pokémon list not found with limit: 20 and offset: 0", Times.Exactly(2));
    }

    [TestMethod]
    public async Task FailedFetchIsNotCached()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        _detailResponse.Setup(r => r.Ok()).Returns(CreateDetail());
        _api.SetupSequence(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Temporary failure"))
            .ReturnsAsync(_detailResponse.Object);

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() => service.GetPokemon("pikachu"));
        Assert.IsNotNull(await service.GetPokemon("pikachu"));
        _api.Verify(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [TestMethod]
    public async Task CancelledRequestDoesNotCallApi()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => service.GetPokemon("pikachu", cancellation.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => service.GetPokemon(20, 0, cancellation.Token));
        _api.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task ConcurrentMissesShareOneApiCall()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var complete = new TaskCompletionSource<IPokemonRetrieveApiResponse?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _detailResponse.Setup(r => r.Ok()).Returns(CreateDetail());
        _api.Setup(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .Returns(() => { started.SetResult(); return complete.Task; });

        var first = service.GetPokemon("pikachu");
        await started.Task;
        var second = service.GetPokemon("pikachu");
        complete.SetResult(_detailResponse.Object);
        await Task.WhenAll(first, second);

        _api.Verify(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task CancelledCallerDoesNotCancelAnotherCaller()
    {
        using var services = CreateServices();
        var service = CreateClient(services);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var complete = new TaskCompletionSource<IPokemonRetrieveApiResponse?>(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken factoryToken = default;
        _detailResponse.Setup(r => r.Ok()).Returns(CreateDetail());
        _api.Setup(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken token) => { factoryToken = token; started.SetResult(); return complete.Task; });
        using var cancellation = new CancellationTokenSource();

        var first = service.GetPokemon("pikachu", cancellation.Token);
        await started.Task;
        var second = service.GetPokemon("pikachu");
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(async () => await first);
        complete.SetResult(_detailResponse.Object);
        Assert.IsNotNull(await second);
        Assert.IsFalse(factoryToken.IsCancellationRequested);
        _api.Verify(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task DistributedCacheRoundTripsFullModels()
    {
        var distributed = new TestDistributedCache();
        using var firstServices = CreateServices(distributed);
        using var secondServices = CreateServices(distributed);
        var first = CreateClient(firstServices);
        var second = CreateClient(secondServices);
        var detail = CreateDetail();
        var list = CreateList();
        _detailResponse.Setup(r => r.Ok()).Returns(detail);
        _listResponse.Setup(r => r.Ok()).Returns(list);
        _api.Setup(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()))
            .ReturnsAsync(_detailResponse.Object);
        _api.Setup(a => a.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_listResponse.Object);

        await first.GetPokemon("pikachu");
        await first.GetPokemon(20, 0);
        var cachedDetail = await second.GetPokemon("pikachu");
        var cachedList = await second.GetPokemon(20, 0);

        Assert.AreEqual(JsonSerializer.Serialize(detail), JsonSerializer.Serialize(cachedDetail));
        Assert.AreEqual(JsonSerializer.Serialize(list), JsonSerializer.Serialize(cachedList));
        _api.Verify(a => a.PokemonRetrieveOrDefaultAsync("pikachu", It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(a => a.PokemonListOrDefaultAsync(20, 0, default, It.IsAny<CancellationToken>()), Times.Once);
    }

    private PokemonApiClientService CreateClient(ServiceProvider services) =>
        new(_api.Object, services.GetRequiredService<HybridCache>(), _logger.Object);

    private void VerifyLog(LogLevel level, string message, Times times) =>
        _logger.Verify(logger => logger.Log(level, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((value, _) => value!.ToString()!.Contains(message)),
            It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);

    private static ServiceProvider CreateServices(IDistributedCache? distributed = null)
    {
        var services = new ServiceCollection().AddLogging();
        if (distributed is not null)
            services.AddSingleton(distributed);
        _ = new HostConfiguration(services);
        services.AddPokemonCache();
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

    private sealed class TestDistributedCache : IDistributedCache
    {
        private readonly MemoryDistributedCache _inner = new(Options.Create(new MemoryDistributedCacheOptions()));
        public byte[]? Get(string key) => _inner.Get(key);
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => _inner.GetAsync(key, token);
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _inner.Set(key, value, options);
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
            _inner.SetAsync(key, value, options, token);
        public void Refresh(string key) => _inner.Refresh(key);
        public Task RefreshAsync(string key, CancellationToken token = default) => _inner.RefreshAsync(key, token);
        public void Remove(string key) => _inner.Remove(key);
        public Task RemoveAsync(string key, CancellationToken token = default) => _inner.RemoveAsync(key, token);
    }
}
