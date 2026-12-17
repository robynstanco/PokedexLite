using PokeSharp.Api;
using PokeSharp.Client;
using PokeSharp.Extensions;
using PokeSharp.Model;

namespace PokedexLite.Api
{
    /// <summary>
    /// The application Program.cs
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

            //Configure PokéSharp Api
            builder.ConfigureApi(options =>
            {
                options.ConfigureJsonOptions(jsonOptions =>
                {
                    // Configure JSON Options
                    jsonOptions.Converters.Add(new PokemonDetailJsonConverter());
                });

                options.AddApiHttpClients(client =>
                {
                    // Configure the HttpClient
                    client.BaseAddress = new Uri(ClientUtils.BASE_ADDRESS);

                }, clientBuilder =>
                {
                    // Configure the HttpClientBuilder
                    clientBuilder
                        .AddTimeoutPolicy(TimeSpan.FromSeconds(5))
                        .AddCircuitBreakerPolicy(10, TimeSpan.FromSeconds(30));
                });
            });
            builder.Services.AddSingleton<IPokemonApi, PokemonApi>();

            builder.Services.AddControllers();

            builder.Services.AddOpenApi();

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

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
