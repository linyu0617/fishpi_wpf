using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Services.Media;

namespace FishPi.Desktop.Views.Controls;

/// <summary>行内表情：优先 Twemoji / 内置彩色 PNG，避免 WPF 单色字体回退。</summary>
public sealed class ChatInlineEmojiChip : Grid
{
    private static readonly Brush FallbackLabelBrush = new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB5));
    private static readonly FontFamily FallbackTextFont = new("Microsoft YaHei UI, Segoe UI");
    private static readonly FontFamily FallbackEmojiFont = new("Segoe UI Emoji, Segoe UI Symbol");

    private readonly Image _image;
    private readonly TextBlock _fallback;
    private GifImageAnimator? _gifAnimator;
    private int _loadSerial;

    public static readonly DependencyProperty ImageUrlProperty =
        DependencyProperty.Register(
            nameof(ImageUrl),
            typeof(string),
            typeof(ChatInlineEmojiChip),
            new PropertyMetadata(null, OnImageUrlChanged));

    public static readonly DependencyProperty FallbackGlyphProperty =
        DependencyProperty.Register(
            nameof(FallbackGlyph),
            typeof(string),
            typeof(ChatInlineEmojiChip),
            new PropertyMetadata(null, OnFallbackGlyphChanged));

    public string? ImageUrl
    {
        get => (string?)GetValue(ImageUrlProperty);
        set => SetValue(ImageUrlProperty, value);
    }

    public string? FallbackGlyph
    {
        get => (string?)GetValue(FallbackGlyphProperty);
        set => SetValue(FallbackGlyphProperty, value);
    }

    public ChatInlineEmojiChip()
    {
        Width = 22;
        Height = 22;
        VerticalAlignment = VerticalAlignment.Center;

        _image = new Image
        {
            Width = 22,
            Height = 22,
            Stretch = Stretch.Uniform,
            Visibility = Visibility.Collapsed,
        };
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);

        _fallback = new TextBlock
        {
            FontFamily = FallbackTextFont,
            FontSize = 11,
            Foreground = FallbackLabelBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Visibility = Visibility.Collapsed,
        };

        Children.Add(_image);
        Children.Add(_fallback);

        Loaded += (_, _) => _ = LoadAsync();
        Unloaded += (_, _) =>
        {
            _loadSerial++;
            ClearPresentation();
        };
    }

    private async Task LoadAsync()
    {
        var serial = ++_loadSerial;
        ClearPresentation();

        var loader = ChatImageLoader.Current;
        if (loader is null)
        {
            ShowAliasFallback();
            return;
        }

        foreach (var candidate in GetCandidateUrls())
        {
            var bytes = await loader.GetEmojiBytesAsync(candidate).ConfigureAwait(true);
            if (serial != _loadSerial || !IsLoaded)
            {
                return;
            }

            if (bytes is null)
            {
                continue;
            }

            if (GifImageAnimator.IsGif(bytes))
            {
                _gifAnimator = new GifImageAnimator(_image);
                _gifAnimator.Start(bytes);
                _image.Visibility = Visibility.Visible;
                return;
            }

            var bitmap = await DecodeBitmapAsync(bytes).ConfigureAwait(true);
            if (serial != _loadSerial || !IsLoaded)
            {
                return;
            }

            if (bitmap is null)
            {
                continue;
            }

            _image.Source = bitmap;
            _image.Visibility = Visibility.Visible;
            return;
        }

        ShowAliasFallback();
    }

    private static async Task<System.Windows.Media.Imaging.BitmapImage?> DecodeBitmapAsync(byte[] bytes)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            return ChatImageLoader.CreateBitmapFromBytes(bytes, 48);
        }

        return await dispatcher.InvokeAsync(() => ChatImageLoader.CreateBitmapFromBytes(bytes, 48)).Task.ConfigureAwait(true);
    }

    private IReadOnlyList<string> GetCandidateUrls()
    {
        var list = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void TryAdd(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return;
            }

            var resolved = ChatImageLoader.Current?.ResolveAbsoluteUrl(url);
            if (string.IsNullOrWhiteSpace(resolved) || !seen.Add(resolved))
            {
                return;
            }

            list.Add(resolved);
        }

        TryAdd(ImageUrl);

        var glyph = FallbackGlyph;
        if (string.IsNullOrWhiteSpace(glyph))
        {
            return list;
        }

        if (ColoredEmojiPreview.TryGetTwemojiUrl(glyph) is { } twemoji)
        {
            TryAdd(twemoji);
        }

        if (glyph.StartsWith(':') && glyph.EndsWith(':') && glyph.Length > 2)
        {
            var alias = glyph[1..^1];
            if (EmojiAliasResolver.TryResolve(alias, out var vditorUrl, out var unicode))
            {
                TryAdd(vditorUrl);
                if (!string.IsNullOrWhiteSpace(unicode))
                {
                    TryAdd(ColoredEmojiPreview.TryGetTwemojiUrl(unicode));
                }
            }
        }

        return list;
    }

    private void ShowAliasFallback()
    {
        var glyph = FallbackGlyph;
        if (string.IsNullOrWhiteSpace(glyph))
        {
            return;
        }

        var isEmoji = ColoredEmojiPreview.IsEmojiGrapheme(glyph);
        _fallback.FontFamily = isEmoji ? FallbackEmojiFont : FallbackTextFont;
        _fallback.FontSize = isEmoji ? 16 : 11;
        _fallback.Foreground = isEmoji ? Brushes.White : FallbackLabelBrush;
        _fallback.Text = glyph;
        _fallback.Visibility = Visibility.Visible;
    }

    private void ClearPresentation()
    {
        _gifAnimator?.Stop();
        _gifAnimator = null;
        _image.Source = null;
        _image.Visibility = Visibility.Collapsed;
        _fallback.Visibility = Visibility.Collapsed;
    }

    private static void OnImageUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChatInlineEmojiChip chip && chip.IsLoaded)
        {
            _ = chip.LoadAsync();
        }
    }

    private static void OnFallbackGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChatInlineEmojiChip chip)
        {
            chip._fallback.Text = chip.FallbackGlyph ?? string.Empty;
        }
    }
}
