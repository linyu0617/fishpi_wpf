using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows.Media.Imaging;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.Services.Media;

public sealed class ChatImageLoader
{
    private const int ThumbnailDecodeWidth = 320;
    private const int FullImageDecodeWidth = 1920;

    private readonly HttpClient _httpClient;
    private readonly Uri _baseUri;
    private readonly ConcurrentDictionary<string, BitmapImage> _thumbnailCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, BitmapImage> _fullCache = new(StringComparer.OrdinalIgnoreCase);

    private static ChatImageLoader? _current;

    private readonly AuthSession _session;

    public ChatImageLoader(FishPiHttpClientFactory httpFactory, AuthSession session)
    {
        _httpClient = httpFactory.HttpClient;
        _session = session;
        _baseUri = httpFactory.HttpClient.BaseAddress ?? new Uri("https://fishpi.cn/");
    }

    public static ChatImageLoader? Current => _current;

    public static void Initialize(ChatImageLoader loader) => _current = loader;

    public string ResolveAbsoluteUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        var trimmed = url.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute))
        {
            return absolute.ToString();
        }

        return new Uri(_baseUri, trimmed).ToString();
    }

    public async Task<BitmapImage?> GetThumbnailAsync(string? imageUrl, CancellationToken cancellationToken = default)
    {
        var key = ResolveAbsoluteUrl(imageUrl);
        if (key.Length == 0)
        {
            return null;
        }

        if (_thumbnailCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var bitmap = await DownloadBitmapAsync(key, ThumbnailDecodeWidth, cancellationToken).ConfigureAwait(false);
        if (bitmap is not null)
        {
            _thumbnailCache[key] = bitmap;
        }

        return bitmap;
    }

    public async Task<BitmapImage?> GetFullImageAsync(string? imageUrl, CancellationToken cancellationToken = default)
    {
        var key = ResolveAbsoluteUrl(imageUrl);
        if (key.Length == 0)
        {
            return null;
        }

        if (_fullCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var bitmap = await DownloadBitmapAsync(key, FullImageDecodeWidth, cancellationToken).ConfigureAwait(false);
        if (bitmap is not null)
        {
            _fullCache[key] = bitmap;
        }

        return bitmap;
    }

    private async Task<BitmapImage?> DownloadBitmapAsync(string absoluteUrl, int decodePixelWidth, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, absoluteUrl);
            if (!string.IsNullOrEmpty(_session.AccessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            if (bytes.Length == 0)
            {
                return null;
            }

            return CreateBitmapFromBytes(bytes, decodePixelWidth);
        }
        catch
        {
            return null;
        }
    }

    private static BitmapImage? CreateBitmapFromBytes(byte[] bytes, int decodePixelWidth)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.DecodePixelWidth = decodePixelWidth;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }
}