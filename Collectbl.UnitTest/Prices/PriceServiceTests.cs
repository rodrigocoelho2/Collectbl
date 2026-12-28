using System.Net;
using System.Text;
using Collectbl.Library.Enums;
using Collectbl.WebApi.Extensions.Time;
using Collectbl.WebApi.Features;
using Collectbl.WebApi.Features.Prices.Models.Entities;
using Collectbl.WebApi.Features.Prices.Repositories;
using Collectbl.WebApi.Features.Prices.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Collectbl.UnitTest.Prices;

/// <summary>
/// A whole check of the price guide against a pretend eBay: the token, the search on each site, the estimate and what
/// is kept. No network, no database.
/// </summary>
public sealed class PriceServiceTests
{
    private const string Page = """
        {"total":5,"itemSummaries":[
          {"itemId":"v1|1|0","title":"Pokemon Yellow Game Boy PAL","price":{"value":"28.00","currency":"EUR"},"conditionId":"3000","itemWebUrl":"https://www.ebay.es/itm/1"},
          {"itemId":"v1|2|0","title":"Pokemon Yellow Gameboy cartucho","price":{"value":"32.00","currency":"EUR"},"conditionId":"3000","itemWebUrl":"https://www.ebay.es/itm/2"},
          {"itemId":"v1|3|0","title":"Pokemon Yellow Game Boy CIB completo","price":{"value":"90.00","currency":"EUR"},"conditionId":"3000","itemWebUrl":"https://www.ebay.es/itm/3"},
          {"itemId":"v1|4|0","title":"Pokemon Yellow Game Boy caja y manual","price":{"value":"100.00","currency":"EUR"},"conditionId":"3000","itemWebUrl":"https://www.ebay.es/itm/4"},
          {"itemId":"v1|5|0","title":"Pokemon Yellow reproduccion Game Boy","price":{"value":"9.00","currency":"EUR"},"conditionId":"1000","itemWebUrl":"https://www.ebay.es/itm/5"}
        ]}
        """;

    [Fact]
    public async Task Refresh_SearchesEverySite_AndKeepsTheGuide()
    {
        var handler = new FakeEbay(Page);
        var repository = new FakePrices();
        var service = Service(handler, repository);

        var problem = await service.RefreshAsync(7);

        Assert.Null(problem);
        var saved = Assert.Single(repository.Saved);
        Assert.Equal(30m, saved.Loose);
        Assert.Equal(2, saved.LooseCount);
        Assert.Equal(95m, saved.Complete);
        Assert.Equal(2, saved.CompleteCount);
        Assert.Null(saved.Sealed);
        Assert.Null(saved.Problem);
        Assert.Equal("EBAY_ES,EBAY_IE", saved.Marketplace);
        Assert.Contains("ebay.es/itm/3", saved.Listings);
        Assert.Equal(1, handler.Tokens);
        Assert.Equal(["EBAY_ES", "EBAY_IE"], handler.Sites);
        Assert.Contains("category_ids=139973", handler.Paths[0]);
    }

    [Fact]
    public async Task Refresh_WhenEbayIsDown_KeepsOnlyTheProblem()
    {
        var repository = new FakePrices();
        var service = Service(new FakeEbay(Page) { Fail = HttpStatusCode.InternalServerError }, repository);

        var problem = await service.RefreshAsync(7);

        Assert.Equal("eBay answered 500", problem);
        Assert.Equal("eBay answered 500", Assert.Single(repository.Saved).Problem);
    }

    [Fact]
    public async Task NotMine_IsLeftOut_AndThePriceIsWorkedOutAgain_WithoutAskingEbay()
    {
        var handler = new FakeEbay(Page);
        var repository = new FakePrices();
        var service = Service(handler, repository);
        await service.RefreshAsync(7);
        var asked = handler.Paths.Count;

        await repository.VerdictAsync(7, "v1|4|0", (byte)ListingVerdict.NotMine);
        Assert.True(await service.RecountAsync(7));

        var saved = repository.Saved[^1];
        Assert.Null(saved.Complete);
        Assert.Equal(30m, saved.Loose);
        Assert.False(saved.Checked);
        Assert.Equal(asked, handler.Paths.Count);
        var row = repository.Listings.Single(static l => l.ListingID == "v1|4|0");
        Assert.Equal((byte)ListingState.LeftOut, row.State);
        Assert.Equal("You said it isn't yours", row.Reason);
    }

    [Fact]
    public async Task ACountedListingThatWent_IsAProbableSale_AndWeighsMore()
    {
        var handler = new FakeEbay(Page) { Ended = ["v1|9|0"] };
        var repository = new FakePrices
        {
            Listings =
            [
                new ListingRow { ProductID = 7, ListingID = "v1|9|0", Site = "EBAY_ES", Title = "Pokemon Yellow Game Boy", Price = 24m, Tier = 1, FirstSeen = DateTime.UtcNow.AddDays(-9), LastSeen = DateTime.UtcNow.AddDays(-1) },
                new ListingRow { ProductID = 7, ListingID = "v1|8|0", Site = "EBAY_ES", Title = "Pokemon Yellow Game Boy", Price = 70m, Tier = 1, FirstSeen = DateTime.UtcNow.AddDays(-9), LastSeen = DateTime.UtcNow.AddDays(-1) },
            ],
        };

        await Service(handler, repository).RefreshAsync(7);

        Assert.Equal(["v1|9|0"], repository.Gone);
        var saved = Assert.Single(repository.Saved);
        Assert.Equal(24m, saved.Loose);
        Assert.Equal(3, saved.LooseCount);
    }

    private static PriceService Service(FakeEbay handler, FakePrices repository)
    {
        var options = Options.Create(new CollectblOptions { ApiKey = "k", EbayClientId = "id", EbayClientSecret = "secret" });
        var ebay = new EbayClient(new Factory(handler), options, TimeProvider.System, NullLogger<EbayClient>.Instance);
        return new PriceService(ebay, repository, options, new LocalDays(options, TimeProvider.System), TimeProvider.System, NullLogger<PriceService>.Instance);
    }

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FakeEbay(string page) : HttpMessageHandler
    {
        public HttpStatusCode? Fail { get; init; }

        public List<string> Ended { get; init; } = [];

        public int Tokens { get; private set; }

        public List<string> Sites { get; } = [];

        public List<string> Paths { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/oauth2/token", StringComparison.Ordinal))
            {
                Tokens++;
                return Task.FromResult(Json("""{"access_token":"t0k3n","expires_in":7200,"token_type":"Application Access Token"}"""));
            }

            if (request.RequestUri.AbsolutePath.Contains("/item/", StringComparison.Ordinal))
            {
                var id = Uri.UnescapeDataString(request.RequestUri.AbsolutePath.Split("/item/")[1]);
                return Task.FromResult(Ended.Contains(id)
                    ? new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") }
                    : Json("""{"estimatedAvailabilities":[{"estimatedAvailabilityStatus":"IN_STOCK"}]}"""));
            }

            Sites.Add(request.Headers.GetValues("X-EBAY-C-MARKETPLACE-ID").Single());
            Paths.Add(request.RequestUri.PathAndQuery);
            return Task.FromResult(Fail is { } status ? new HttpResponseMessage(status) { Content = new StringContent("{}") } : Json(page));
        }

        private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }

    private sealed class FakePrices : IPriceRepository
    {
        public List<PriceSave> Saved { get; } = [];

        public Task<List<PriceTargetRow>> TargetsAsync(DateTime checkedBefore, int take) => Task.FromResult(new List<PriceTargetRow>());

        public Task<PriceTargetRow?> GetAsync(int productId) => Task.FromResult<PriceTargetRow?>(new PriceTargetRow
        {
            ProductID = productId,
            ProductKey = "g1-gb-1",
            Kind = (byte)ItemKind.Game,
            Name = "Pokémon Yellow Version: Special Pikachu Edition",
            PlatformKey = "gb",
            Region = (byte)Region.Pal,
        });

        public Task SaveAsync(PriceSave save)
        {
            Saved.Add(save);
            return Task.CompletedTask;
        }

        public Task<List<PriceDayRow>> HistoryAsync(int productId, DateOnly from) => Task.FromResult(new List<PriceDayRow>());

        public Task SetQueryAsync(int productId, string? query) => Task.CompletedTask;

        public List<ListingRow> Listings { get; set; } = [];

        public List<string> Gone { get; } = [];

        public Task<List<ListingRow>> ListingsAsync(int productId) => Task.FromResult(Listings);

        public Task SaveListingsAsync(int productId, IReadOnlyList<ListingRow> rows, IReadOnlyList<string> gone, bool seen)
        {
            Gone.AddRange(gone);
            foreach (var row in rows)
            {
                var old = Listings.FirstOrDefault(l => l.ListingID == row.ListingID);
                row.Verdict = old?.Verdict ?? 0;
                row.FirstSeen = old?.FirstSeen ?? DateTime.UtcNow;
                Listings = [.. Listings.Where(l => l != old), row];
            }

            return Task.CompletedTask;
        }

        public Task<bool> VerdictAsync(int productId, string listingId, byte verdict)
        {
            var row = Listings.FirstOrDefault(l => l.ListingID == listingId);
            if (row is not null)
            {
                row.Verdict = verdict;
            }

            return Task.FromResult(row is not null);
        }

        public Task<List<ListingRow>> QuestionsAsync(Guid userId) => Task.FromResult(Listings);
    }
}
