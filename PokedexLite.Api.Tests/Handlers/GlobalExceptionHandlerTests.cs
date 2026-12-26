using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using PokedexLite.Api.Handlers;

namespace PokedexLite.Api.Tests.Handlers;

[TestClass]
public class GlobalExceptionHandlerTests
{
    private readonly Mock<ILogger<GlobalExceptionHandler>> _loggerMock = new();
    private readonly Mock<IProblemDetailsService> _problemDetailsServiceMock = new();

    private GlobalExceptionHandler? _handler;

    [TestMethod]
    public void ConstructorThrowsWhenLoggerIsNull()
    {
        // Assert
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new GlobalExceptionHandler(null!, _problemDetailsServiceMock.Object));
    }

    [TestMethod]
    public void ConstructorThrowsWhenProblemDetailsServiceIsNull()
    {
        // Assert
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            new GlobalExceptionHandler(_loggerMock.Object, null!));
    }

    [TestMethod]
    [DataRow("ArgumentNullException", StatusCodes.Status400BadRequest)]
    [DataRow("ArgumentException", StatusCodes.Status400BadRequest)]
    [DataRow("KeyNotFoundException", StatusCodes.Status404NotFound)]
    [DataRow("InvalidOperationException", StatusCodes.Status500InternalServerError)]
    public async Task TryHandleAsyncMapsExceptionAndWritesProblemDetails(string exceptionName, int expectedStatusCode)
    {
        // Arrange
        ProblemDetailsContext? capturedContext = null;

        _problemDetailsServiceMock
            .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(context => capturedContext = context)
            .ReturnsAsync(true);

        _handler = new GlobalExceptionHandler(_loggerMock.Object, _problemDetailsServiceMock.Object);

        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "test-trace-id"
        };
        httpContext.Request.Path = "/api/pokemon/1";

        var exception = CreateException(exceptionName);
        var beforeHandling = DateTime.UtcNow;

        // Act
        var handled = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);
        var afterHandling = DateTime.UtcNow;

        // Assert
        Assert.IsTrue(handled);
        Assert.AreEqual(expectedStatusCode, httpContext.Response.StatusCode);
        Assert.IsNotNull(capturedContext);
        Assert.AreSame(httpContext, capturedContext.HttpContext);

        var problemDetails = capturedContext.ProblemDetails;
        Assert.AreEqual(expectedStatusCode, problemDetails.Status);
        Assert.AreEqual("An unhandled exception occurred!", problemDetails.Title);
        Assert.AreEqual(exception.Message, problemDetails.Detail);
        Assert.AreEqual(httpContext.Request.Path.ToString(), problemDetails.Instance);
        Assert.AreEqual("test-trace-id", problemDetails.Extensions["traceId"]);

        Assert.IsInstanceOfType<DateTime>(problemDetails.Extensions["timestamp"]);
        var timestamp = problemDetails.Extensions["timestamp"] is DateTime value
            ? value
            : throw new AssertFailedException("timestamp should be a DateTime.");
        Assert.IsTrue(timestamp >= beforeHandling && timestamp <= afterHandling,
            $"Timestamp '{timestamp:O}' should be created while handling the exception.");

        VerifyLog(LogLevel.Error, "test-trace-id");

        _loggerMock.VerifyNoOtherCalls();

        _problemDetailsServiceMock
            .Verify(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()), 
            Times.Once);

        _problemDetailsServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow("ArgumentNullException", StatusCodes.Status400BadRequest)]
    [DataRow("ArgumentException", StatusCodes.Status400BadRequest)]
    [DataRow("KeyNotFoundException", StatusCodes.Status404NotFound)]
    [DataRow("InvalidOperationException", StatusCodes.Status500InternalServerError)]
    public async Task TryHandleAsyncReturnsFalseAndLogsWhenProblemDetailsCannotBeWritten(string exceptionName, int expectedStatusCode)
    {
        // Arrange
        _problemDetailsServiceMock
            .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .ReturnsAsync(false);

        _handler = new GlobalExceptionHandler(_loggerMock.Object, _problemDetailsServiceMock.Object);
        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "failed-write-trace-id"
        };

        var exception = CreateException(exceptionName);

        // Act
        var handled = await _handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        // Assert
        Assert.IsFalse(handled);
        Assert.AreEqual(expectedStatusCode, httpContext.Response.StatusCode);

        VerifyLog(LogLevel.Error, "An unhandled exception occurred. TraceId: failed-write-trace-id.");

        VerifyLog(LogLevel.Error, "Failed to write ProblemDetails response for TraceId: failed-write-trace-id.");

        _loggerMock.VerifyNoOtherCalls();

        _problemDetailsServiceMock
            .Verify(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()),
            Times.Once);

        _problemDetailsServiceMock.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow("ArgumentNullException", StatusCodes.Status400BadRequest)]
    [DataRow("ArgumentException", StatusCodes.Status400BadRequest)]
    [DataRow("KeyNotFoundException", StatusCodes.Status404NotFound)]
    [DataRow("InvalidOperationException", StatusCodes.Status500InternalServerError)]
    public async Task TryHandleAsyncPropagatesProblemDetailsWriteException(string exceptionName, int expectedStatusCode)
    {
        // Arrange
        var expectedException = new InvalidOperationException("Unable to write problem details.");

        _problemDetailsServiceMock
            .Setup(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .ThrowsAsync(expectedException);

        _handler = new GlobalExceptionHandler(_loggerMock.Object, _problemDetailsServiceMock.Object);
        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "write-exception-trace-id"
        };

        var exception = CreateException(exceptionName);

        // Act
        var propagatedException = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            _handler.TryHandleAsync(httpContext, exception, CancellationToken.None).AsTask());

        // Assert
        Assert.AreSame(expectedException, propagatedException);
        Assert.AreEqual(expectedStatusCode, httpContext.Response.StatusCode);

        VerifyLog(LogLevel.Error, "An unhandled exception occurred. TraceId: write-exception-trace-id.");

        _loggerMock.VerifyNoOtherCalls();

        _problemDetailsServiceMock
            .Verify(service => service.TryWriteAsync(It.IsAny<ProblemDetailsContext>()),
            Times.Once);

        _problemDetailsServiceMock.VerifyNoOtherCalls();
    }

    private static Exception CreateException(string exceptionName) => exceptionName switch
    {
        "ArgumentNullException" => new ArgumentNullException("argument is null"),
        "ArgumentException" => new ArgumentException("Invalid argument"),
        "KeyNotFoundException" => new KeyNotFoundException("Not found"),
        _ => new InvalidOperationException("Unexpected failure")
    };

    private void VerifyLog(LogLevel logLevel, string log)
    {
        _loggerMock
            .Verify(x => x.Log(logLevel, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v!.ToString()!.Contains(log)),
            It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
