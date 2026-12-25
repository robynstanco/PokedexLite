using PokedexLite.Api.Handlers;
using PokedexLite.Api.Services.Implementations;
using PokedexLite.Api.Services.Interfaces;
using PokeSharp.Client;
using PokeSharp.Extensions;

namespace PokedexLite.Api;

/// <summary>
/// The application Program.cs.
/// </summary>
public class Program
{
    /// <summary>
    /// The starting point of the application.
    /// </summary>
    /// <param name="args">The application arguments, if any.</param>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Configure PokéSharp Api Client.
        builder.ConfigureApi(options =>
        {
            options.AddApiHttpClients(client =>
            {
                client.BaseAddress = new Uri(ClientUtils.BASE_ADDRESS);

            }, clientBuilder =>
            {
                clientBuilder
                    .AddTimeoutPolicy(TimeSpan.FromSeconds(5))
                    .AddCircuitBreakerPolicy(10, TimeSpan.FromSeconds(30));
            });
        });

        builder.Services.AddControllers();

        // Configure Global ProblemDetails and ExceptionHandlers.
        builder.Services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = details =>
            {
                details.ProblemDetails.Extensions["traceId"] = details.HttpContext?.TraceIdentifier;
                details.ProblemDetails.Extensions["timestamp"] = DateTime.UtcNow;
            };
        });
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        // Configure caching, logging, OpenApi, and additional services.
        builder.Services.AddMemoryCache(options =>
        {
            // Cache size is measured in logical units, not bytes.
            options.SizeLimit = 10_000;
        });
        builder.Services.AddLogging();
        builder.Services.AddSingleton<IPokemonApiClientService, PokemonApiClientService>();
        builder.Services.AddOpenApi();

        var app = builder.Build();

        app.UseExceptionHandler();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();

            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "v1");
            });
        }

        app.UseHttpsRedirection();
        app.UseAuthorization();
        app.MapControllers();
        app.Run();
    }
}
