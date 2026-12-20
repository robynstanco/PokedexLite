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
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new PokemonController(null!));
    }

    [TestMethod]
    public async Task GetPokemonReturnsOkWhenPokemonIsFound()
    {
        // Arrange
        var searchId = "pikachu";
        var pokemonDetail = new PokemonDetail(
            25, searchId,
            [], [], [], [], [],
            "", [], null!, null!, null!,
            [], [], [], [],
            default, default, default, default, default);

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(searchId))
            .ReturnsAsync(pokemonDetail);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(searchId);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);

        var okResult = (OkObjectResult)result;
        Assert.AreSame(pokemonDetail, okResult.Value);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(searchId), 
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonReturnsNotFoundWhenPokemonIsMissing()
    {
        var searchId = "missing-pokemon";

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(searchId))
            .ReturnsAsync((PokemonDetail?)null);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        var result = await _pokemonController.GetPokemon(searchId);

        Assert.IsInstanceOfType<NotFoundResult>(result);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(searchId),
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonListReturnsOkWhenPokemonsAreFound()
    {
        // Arrange
        var limit = 20;
        var offset = 40;
        var pokemonList = new PaginatedPokemonSummaryList(limit, [], default, default);

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(limit, offset))
            .ReturnsAsync(pokemonList);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(limit, offset);

        // Assert
        Assert.IsInstanceOfType<OkObjectResult>(result);

        var okResult = (OkObjectResult)result;
        Assert.AreSame(pokemonList, okResult.Value);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(limit, offset),
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetPokemonListReturnsNotFoundWhenPokemonsAreMissing()
    {
        // Arrange
        var limit = 20;
        var offset = 40;

        _pokemonApiClientServiceMock
            .Setup(service => service.GetPokemon(limit, offset))
            .ReturnsAsync((PaginatedPokemonSummaryList?)null);

        _pokemonController = new PokemonController(_pokemonApiClientServiceMock.Object);

        // Act
        var result = await _pokemonController.GetPokemon(limit, offset);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(result);

        _pokemonApiClientServiceMock
            .Verify(service => service.GetPokemon(limit, offset),
            Times.Once);

        _pokemonApiClientServiceMock.VerifyNoOtherCalls();
    }
}
