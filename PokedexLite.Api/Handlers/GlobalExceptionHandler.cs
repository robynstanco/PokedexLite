using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace PokedexLite.Api.Handlers;

/// <summary>
/// A custom global exception handler.
/// </summary>
/// <param name="logger">The logger.</param>
/// <param name="problemDetailsService">The problem details service.</param>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger = logger 
        ?? throw new ArgumentNullException(nameof(logger));

    private readonly IProblemDetailsService _problemDetailsService = problemDetailsService 
        ?? throw new ArgumentNullException(nameof(problemDetailsService));

    /// <inheritdoc/>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, 
        Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "An unhandled exception occurred. TraceId: {TraceId}", 
            httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = exception switch
        {
            ArgumentNullException => StatusCodes.Status400BadRequest,
            ArgumentException => StatusCodes.Status400BadRequest,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError
        };

        //No concerns on logging sensitive information here, since this is just a Pokemon Api Project with no sensitive data.
        var customProblemDetails = new ProblemDetails
        {
            Status = httpContext.Response.StatusCode,
            Title = "An unhandled exception occurred!",
            Detail = exception.Message,
            Instance = httpContext.Request.Path
        };
        customProblemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;
        customProblemDetails.Extensions["timestamp"] = DateTime.UtcNow;

        var hasWrittenProblemDetails = await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = customProblemDetails
        });

        if (!hasWrittenProblemDetails)
        {
            _logger.LogError("Failed to write ProblemDetails response for TraceId: {TraceId}",
                httpContext.TraceIdentifier);
        }

        return hasWrittenProblemDetails;
    }
}
