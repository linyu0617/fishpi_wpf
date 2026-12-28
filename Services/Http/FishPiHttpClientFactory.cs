using System.Net;
using System.Net.Http;
using FishPi.Desktop.Options;

namespace FishPi.Desktop.Services.Http;

public sealed class FishPiHttpClientFactory : IDisposable
{
    private readonly CookieContainer _cookieContainer;
    private readonly HttpClient _httpClient;
    private readonly HttpClientHandler _handler;

    public FishPiHttpClientFactory(FishPiOptions options, CookieSessionStore cookieStore)
    {
        _cookieContainer = new CookieContainer();
        cookieStore.LoadInto(_cookieContainer);

        _handler = new HttpClientHandler
        {
            CookieContainer = _cookieContainer,
            UseCookies = true,
            AutomaticDecompression = DecompressionMethods.All
        };

        _httpClient = new HttpClient(_handler)
        {
            BaseAddress = cookieStore.BaseUri,
            Timeout = TimeSpan.FromSeconds(60)
        };

        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "FishPi.Desktop/0.1 (WPF)");
    }

    public HttpClient HttpClient => _httpClient;

    public CookieContainer CookieContainer => _cookieContainer;

    public void Dispose()
    {
        _httpClient.Dispose();
        _handler.Dispose();
    }
}