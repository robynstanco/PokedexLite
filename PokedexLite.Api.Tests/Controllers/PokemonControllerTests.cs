using Microsoft.AspNetCore.Mvc;
using Moq;
using PokedexLite.Api.Controllers;
using PokedexLite.Api.Services.Interfaces;
using PokeSharp.Model;

namespace PokedexLite.Api.Tests.Controllers;

[TestClass]
public class PokemonControllerTests
{
    private readonly Mock<IPokemonApiClientService> _pokemonApiClientServiceMock = new();

    private PokemonController? _pokemonController;

    [TestMethod]
    public void ConstructorThrowsWhenPokemonApiClientServiceIsNull()
    {
        // Assert
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new PokemonController(null!));
    }

    [TestMethod]
    public async Task GetPokemonReturnsOkWhenPokemonIsFound()
    {
        // Arrange
        var searchId = "pikachu";

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var pokemonDetail = new PokemonDetail(
            25, searchId,
            [], [], [], [], [],
            "", [], null!, null!, null!,
            [], [], [], [],
            default, default, default, default, default);

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(searchId, cancellationToken))
            .ReturnsAsync(pokemonDetail);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(searchId, cancellationToken);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);

        var okResult = (OkObjectResult)result;
        Assert.AreSame(pokemonDetail, okResult.Value);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(searchId, cancellationToken),
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonReturnsNotFoundWhenPokemonIsMissing()
    {
        // Arrange
        var searchId = "missing-pokemon";

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(searchId, cancellationToken))
            .ReturnsAsync((PokemonDetail?)null);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(searchId, cancellationToken);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(result);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(searchId, cancellationToken),
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonListReturnsBadRequestWhenLimitIsInvalid()
    {
        // Arrange
        var limit = -333;
        var offset = 0;

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(limit, offset, cancellationToken);

        // Assert
        Assert.IsInstanceOfType<BadRequestObjectResult>(result);

        var badRequestResult = (BadRequestObjectResult)result;

        Assert.AreEqual("Limit must be between 1 and 100 and offset must be greater than or equal to 0.", badRequestResult.Value);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(101, 0)]
    [DataRow(1, -1)]
    public async Task GetPokemonListReturnsBadRequestForPaginationBoundaryValues(int limit, int offset)
    {
        // Arrange
        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(limit, offset);

        // Assert
        Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(100)]
    public async Task GetPokemonListAcceptsPaginationLimitBoundaries(int limit)
    {
        // Arrange
        const int offset = 0;
        var pokemonList = new PaginatedPokemonSummaryList(limit, [], default, default);
        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(limit, offset, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pokemonList);
        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(limit, offset);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreSame(pokemonList, ((OkObjectResult)result).Value);
        _pokemonApiClientServiceMock.Verify(
            service => service.GetPokemon(limit, offset, It.IsAny<CancellationToken>()),
            Times.Once);
        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonListReturnsOkWhenPokemonsAreFound()
    {
        // Arrange
        var limit = 20;
        var offset = 40;

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        var pokemonList = new PaginatedPokemonSummaryList(limit, [], default, default);

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(limit, offset, cancellationToken))
            .ReturnsAsync(pokemonList);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(limit, offset, cancellationToken);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);

        var okResult = (OkObjectResult)result;
        Assert.AreSame(pokemonList, okResult.Value);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(limit, offset, cancellationToken),
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonListReturnsNotFoundWhenPokemonsAreMissing()
    {
        // Arrange
        var limit = 20;
        var offset = 40;

        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(limit, offset, cancellationToken))
            .ReturnsAsync((PaginatedPokemonSummaryList?)null);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(limit, offset, cancellationToken);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(result);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(limit, offset, cancellationToken),
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }
}
