using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using System.Windows.Media.Imaging;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.Services.Media;

public sealed class ChatImageLoader
{
    private const int ThumbnailDecodeWidth = 320;
    private const int EmojiDecodeWidth = 48;
    private const int FullImageDecodeWidth = 1920;

    private readonly HttpClient _httpClient;
    private readonly Uri _baseUri;
    private readonly ConcurrentDictionary<string, byte[]> _bytesCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, BitmapImage> _thumbnailCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, BitmapImage> _emojiCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, BitmapImage> _fullCache = new(StringComparer.OrdinalIgnoreCase);

    private static ChatImageLoader? _current;

    private static readonly HttpClient PublicEmojiHttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(20),
    };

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

    public async Task<byte[]?> GetImageBytesAsync(string? imageUrl, CancellationToken cancellationToken = default)
    {
        var key = ResolveAbsoluteUrl(imageUrl);
        if (key.Length == 0)
        {
            return null;
        }

        if (_bytesCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var bytes = await DownloadBytesAsync(key, cancellationToken).ConfigureAwait(false);
        if (bytes is not null)
        {
            _bytesCache[key] = bytes;
        }

        return bytes;
    }

    public async Task<BitmapImage?> GetEmojiBitmapAsync(string? imageUrl, CancellationToken cancellationToken = default)
    {
        var key = ResolveAbsoluteUrl(imageUrl);
        if (key.Length == 0)
        {
            return null;
        }

        if (_emojiCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var bytes = IsPublicEmojiAsset(key)
            ? await DownloadPublicEmojiBytesAsync(key, cancellationToken).ConfigureAwait(false)
            : await GetImageBytesAsync(imageUrl, cancellationToken).ConfigureAwait(false);
        if (bytes is null || GifImageAnimator.IsGif(bytes))
        {
            return null;
        }

        var bitmap = await DecodeEmojiBitmapOnUiAsync(() => CreateBitmapFromBytes(bytes, EmojiDecodeWidth))
            .ConfigureAwait(true);
        if (bitmap is not null)
        {
            _emojiCache[key] = bitmap;
        }

        return bitmap;
    }

    private static async Task<BitmapImage?> DecodeEmojiBitmapOnUiAsync(Func<BitmapImage?> decode)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            return decode();
        }

        return await dispatcher.InvokeAsync(decode).Task.ConfigureAwait(true);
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

        var bytes = await GetImageBytesAsync(imageUrl, cancellationToken).ConfigureAwait(false);
        if (bytes is null || GifImageAnimator.IsGif(bytes))
        {
            return null;
        }

        var bitmap = CreateBitmapFromBytes(bytes, ThumbnailDecodeWidth);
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

        var bytes = await GetImageBytesAsync(imageUrl, cancellationToken).ConfigureAwait(false);
        if (bytes is null || GifImageAnimator.IsGif(bytes))
        {
            return null;
        }

        var bitmap = CreateBitmapFromBytes(bytes, FullImageDecodeWidth);
        if (bitmap is not null)
        {
            _fullCache[key] = bitmap;
        }

        return bitmap;
    }

    public static BitmapImage? CreateBitmapFromBytes(byte[] bytes, int decodePixelWidth) => CreateStaticBitmap(bytes, decodePixelWidth);

    private async Task<byte[]?> DownloadPublicEmojiBytesAsync(string absoluteUrl, CancellationToken cancellationToken)
    {
        if (_bytesCache.TryGetValue(absoluteUrl, out var cached))
        {
            return cached;
        }

        try
        {
            using var response = await PublicEmojiHttpClient.GetAsync(absoluteUrl, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            if (bytes.Length == 0)
            {
                return null;
            }

            _bytesCache[absoluteUrl] = bytes;
            return bytes;
        }
        catch
        {
            return null;
        }
    }

    private async Task<byte[]?> DownloadBytesAsync(string absoluteUrl, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, absoluteUrl);
            if (ShouldAuthorizeRequest(absoluteUrl) && !string.IsNullOrEmpty(_session.AccessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _session.AccessToken);
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            return bytes.Length == 0 ? null : bytes;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsPublicEmojiAsset(string absoluteUrl)
    {
        if (!Uri.TryCreate(absoluteUrl, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (uri.Host.Contains("jsdelivr.net", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (uri.Host.Contains("fishpi.cn", StringComparison.OrdinalIgnoreCase) &&
            uri.AbsolutePath.Contains("/emoji/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private bool ShouldAuthorizeRequest(string absoluteUrl)
    {
        if (!Uri.TryCreate(absoluteUrl, UriKind.Absolute, out var uri))
        {
            return true;
        }

        if (IsPublicEmojiAsset(absoluteUrl))
        {
            return false;
        }

        return uri.Host.Contains("fishpi.cn", StringComparison.OrdinalIgnoreCase);
    }

    private static BitmapImage? LoadFrozenBitmapFromUri(string absoluteUrl, int decodePixelWidth)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(absoluteUrl, UriKind.Absolute);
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

    private static BitmapImage? CreateStaticBitmap(byte[] bytes, int decodePixelWidth)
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