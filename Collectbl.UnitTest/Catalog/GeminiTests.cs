using System.Net;
using System.Text;
using Collectbl.Library.Enums;
using Collectbl.WebApi.Features;
using Collectbl.WebApi.Features.Catalog.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Collectbl.UnitTest.Catalog;

/// <summary>
/// Reading a photo with Gemini, which is often overloaded: it's tried again, then the next model is asked.
/// </summary>
public sealed class GeminiTests
{
    private const string Answer = """{"candidates":[{"content":{"parts":[{"text":"{\"games\":[{\"title\":\"Pokémon Emerald Version\",\"platform\":\"gba\",\"kind\":\"game\",\"box\":true,\"sure\":true},{\"title\":\"Metroid\",\"platform\":\"nope\",\"kind\":\"game\",\"sure\":false},{\"title\":\" \"}]}"}]}}]}""";

    [Fact]
    public async Task WhenTheFirstModelIsOverloaded_TheNextOneReadsIt()
    {
        var handler = new FakeGemini(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);

        var games = await Client(handler).ReadShelfAsync("AAAA", "image/jpeg");

        Assert.Equal(["one", "one", "two"], handler.Models);
        Assert.Equal(2, games.Count);
        Assert.Equal("gba", games[0].PlatformKey);
        Assert.True(games[0].HasBox);
        Assert.Null(games[1].PlatformKey);
        Assert.False(games[1].Sure);
        Assert.Equal(ItemKind.Game, games[1].Kind);
    }

    [Fact]
    public async Task WhenEveryModelIsOverloaded_ItSaysItsBusy()
    {
        var handler = new FakeGemini(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, HttpStatusCode.TooManyRequests, HttpStatusCode.ServiceUnavailable);

        var busy = false;
        try
        {
            await Client(handler).ReadShelfAsync("AAAA", "image/jpeg");
        }
        catch (PhotoUnreadableException exception)
        {
            busy = exception.Busy;
        }

        Assert.True(busy);
        Assert.Equal(4, handler.Models.Count);
    }

    private static GeminiClient Client(FakeGemini handler) => new(
        new Factory(handler),
        Options.Create(new CollectblOptions { ApiKey = "k", AiApiKey = "key", AiModels = "one, two" }),
        TimeProvider.System,
        NullLogger<GeminiClient>.Instance);

    private sealed class Factory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FakeGemini(params HttpStatusCode[] answers) : HttpMessageHandler
    {
        public List<string> Models { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Models.Add(request.RequestUri!.AbsolutePath.Split('/')[^1].Split(':')[0]);
            var status = answers[Models.Count - 1];
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(status == HttpStatusCode.OK ? Answer : """{"error":{"message":"The model is overloaded."}}""", Encoding.UTF8, "application/json"),
            });
        }
    }
}
