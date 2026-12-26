using PokedexLite.Api.Handlers;
using PokedexLite.Api.Extensions;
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

        // Configure CORS policy for frontend applications.
        const string frontendCorsPolicy = "FrontendCorsPolicy";

        builder.Services.AddCors(options =>
        {
            options.AddPolicy(frontendCorsPolicy, policy =>
            {
                var allowedOrigins = builder.Configuration
                    .GetSection("Cors:AllowedOrigins")
                    .Get<string[]>() ?? [];

                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                }
            });
        });

        // Configure ProblemDetails and ExceptionHandler.
        builder.Services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = details =>
            {
                details.ProblemDetails.Extensions["traceId"] = details.HttpContext?.TraceIdentifier;
                details.ProblemDetails.Extensions["timestamp"] = DateTime.UtcNow;
            };
        });
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        // Configure hybrid caching, logging, and OpenApi.
        builder.Services.AddCustomHybridCache();
        builder.Services.AddLogging();
        builder.Services.AddOpenApi();

        // Configure additional services.
        builder.Services.AddSingleton<IPokemonApiClientService, PokemonApiClientService>();

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();

            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "v1");
            });
        }

        app.UseExceptionHandler();

        app.UseHttpsRedirection();

        app.UseCors(frontendCorsPolicy);

        app.UseAuthorization();

        app.MapControllers();

        app.Run();
    }
}
