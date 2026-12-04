using System.Net;
using System.Text;
using Collectbl.WebApi.Features;
using Collectbl.WebApi.Features.Catalog;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Collectbl.UnitTest.Catalog;

/// <summary>
/// IGDB takes four requests a second: when it answers 429 the catalog waits and asks again, instead of coming back
/// empty (which made an imported list's games go in without covers).
/// </summary>
public sealed class IgdbBusyTests
{
    [Fact]
    public async Task Search_WhenIgdbIsBusy_WaitsAndAsksAgain()
    {
        var handler = new FakeIgdb(busyFirst: 2);
        var catalog = Catalog(handler);

        var games = await catalog.SearchAsync("Grand Theft Auto V", "ps4", 5);

        var game = Assert.Single(games);
        Assert.Equal("Grand Theft Auto V", game.Name);
        Assert.Equal(3, handler.Searches);
    }

    [Fact]
    public async Task Search_WhenIgdbStaysBusy_SaysTheCatalogIsUnavailable()
    {
        var handler = new FakeIgdb(busyFirst: 10);
        var catalog = Catalog(handler);

        await Assert.ThrowsAsync<CatalogUnavailableException>(() => catalog.SearchAsync("God of War", "ps4", 5));
        Assert.Equal(4, handler.Searches);
    }

    private static IgdbCatalog Catalog(FakeIgdb handler) => new(
        new Factory(handler),
        Options.Create(new CollectblOptions { IgdbClientId = "id", IgdbClientSecret = "secret", IgdbUrl = "https://igdb.test/v4/", TwitchTokenUrl = "https://twitch.test/token" }),
        TimeProvider.System,
        NullLogger<IgdbCatalog>.Instance);

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FakeIgdb(int busyFirst) : HttpMessageHandler
    {
        public int Searches { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.Host == "twitch.test")
            {
                return Task.FromResult(Json("""{"access_token":"t","expires_in":3600}"""));
            }

            Searches++;
            if (Searches <= busyFirst)
            {
                var busy = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
                busy.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(10));
                return Task.FromResult(busy);
            }

            return Task.FromResult(Json("""[{"id":1020,"name":"Grand Theft Auto V","cover":{"image_id":"co2lbd"},"first_release_date":1379376000,"platforms":[48]}]"""));
        }

        private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
