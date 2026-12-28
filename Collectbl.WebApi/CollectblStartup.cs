using System.Text.Json.Serialization;
using Collectbl.WebApi.Extensions.Authentication;
using Collectbl.WebApi.Extensions.Data;
using Collectbl.WebApi.Extensions.Globalization;
using Collectbl.WebApi.Extensions.Mvc;
using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features;
using Collectbl.WebApi.Features.Catalog;
using Collectbl.WebApi.Features.Catalog.Services;
using Collectbl.WebApi.Features.Deals.Services;
using Collectbl.WebApi.Features.Items.Repositories;
using Collectbl.WebApi.Features.Items.Services;
using Collectbl.WebApi.Features.Jobs;
using Collectbl.WebApi.Features.Prices.Repositories;
using Collectbl.WebApi.Features.Prices.Services;
using Collectbl.WebApi.Features.Sets.Repositories;
using Collectbl.WebApi.Features.Sets.Services;
using Collectbl.WebApi.Features.Users.Repositories;
using Collectbl.WebApi.Features.Users.Services;
using Collectbl.WebApi.Features.Values.Repositories;
using Collectbl.WebApi.Features.Values.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Collectbl.WebApi;

/// <summary>
/// Service registration and request pipeline of the WebApi.
/// </summary>
internal static class CollectblStartup
{
    private const string UserAgent = "Collectbl/1.0 (+https://github.com/rodrigocoelho2/Collectbl)";

    /// <summary>
    /// Registers every service. All services and repositories are singletons; each repository is registered before its
    /// service. With IGDB credentials the catalog is IGDB, without them everything is added by hand; with an eBay
    /// keyset the price guide is on, without it only the values typed count.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="environment">The hosting environment.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddCollectbl(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        var section = configuration.GetSection(CollectblOptions.SectionName);
        var options = section.Get<CollectblOptions>() ?? new CollectblOptions();
        services.AddOptions<CollectblOptions>()
            .Bind(section)
            .Validate(static o => !string.IsNullOrWhiteSpace(o.ApiKey), "Collectbl:ApiKey is required (env Collectbl__ApiKey, COLLECTBL_API_KEY in .env).")
            .Validate(
                static o => string.IsNullOrWhiteSpace(o.IgdbClientId) == string.IsNullOrWhiteSpace(o.IgdbClientSecret),
                "Set both IGDB_CLIENT_ID and IGDB_CLIENT_SECRET (a Twitch application), or neither.")
            .Validate(
                static o => string.IsNullOrWhiteSpace(o.EbayClientId) == string.IsNullOrWhiteSpace(o.EbayClientSecret),
                "Set both EBAY_CLIENT_ID and EBAY_CLIENT_SECRET (an eBay keyset: App ID and Cert ID), or neither.")
            .ValidateOnStart();

        services.AddControllers()
            .ConfigureApplicationPartManager(manager => manager.FeatureProviders.Add(new InternalControllerFeatureProvider()))
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, null);
        services.AddAuthorization();

        if (environment.IsDevelopment())
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(o => o.EnableAnnotations());
        }

        // Outgoing calls: Twitch (the token) and IGDB; eBay (the token, the listings).
        services.AddHttpClient(IgdbCatalog.HttpClientName, static client =>
        {
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });
        services.AddHttpClient(EbayClient.HttpClientName, static client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });

        services.AddHttpClient(GeminiClient.HttpClientName, static client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        });

        // Infrastructure
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<LocalDays>();
        services.AddSingleton<IGlobalizationHelper, GlobalizationHelper>();
        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();

        // The catalog
        if (options.HasIgdb)
        {
            services.AddSingleton<IGameCatalog, IgdbCatalog>();
        }
        else
        {
            services.AddSingleton<IGameCatalog, NoCatalog>();
        }

        // Repositories
        services.AddSingleton<IUserRepository, UserRepository>();
        services.AddSingleton<IItemRepository, ItemRepository>();
        services.AddSingleton<IPriceRepository, PriceRepository>();
        services.AddSingleton<IValueRepository, ValueRepository>();
        services.AddSingleton<ISetRepository, SetRepository>();

        // Services
        services.AddSingleton<IUserService, UserService>();
        services.AddSingleton<EbayClient>();
        services.AddSingleton<PriceService>();
        services.AddSingleton<ValueService>();
        services.AddSingleton<IItemService, ItemService>();
        services.AddSingleton<ISetService, SetService>();
        services.AddSingleton<IDealService, DealService>();
        services.AddSingleton<GeminiClient>();
        services.AddSingleton<ICatalogService, CatalogService>();

        // What Collectbl does on its own: the daily price check and the day's value of every collection.
        services.AddHostedService<CollectblJobs>();

        return services;
    }

    /// <summary>
    /// Configures the request pipeline.
    /// </summary>
    /// <param name="app">The application.</param>
    /// <returns>The application.</returns>
    public static WebApplication UseCollectbl(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        var settings = app.Services.GetRequiredService<IOptions<CollectblOptions>>().Value;
        app.Logger.LogInformation(
            "Game catalog: {Catalog}",
            settings.HasIgdb ? "IGDB" : "none (set IGDB_CLIENT_ID and IGDB_CLIENT_SECRET for IGDB; until then games are added by hand)");
        app.Logger.LogInformation(
            "Price guide: {Prices}",
            settings.HasEbay ? "eBay (" + string.Join(", ", settings.Marketplaces) + ")" : "off (set EBAY_CLIENT_ID and EBAY_CLIENT_SECRET)");

        app.Logger.LogInformation(
            "Photos: {Photos}",
            settings.HasAi ? "Gemini (" + settings.AiModels + ")" : "off (set COLLECTBL_AI_API_KEY)");

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}
