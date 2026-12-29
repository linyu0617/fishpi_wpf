using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Services.Media;

namespace FishPi.Desktop.Views.Controls;

/// <summary>行内表情：优先 Twemoji / 内置彩色 PNG，避免 WPF 单色字体回退。</summary>
public sealed class ChatInlineEmojiChip : Grid
{
    private static readonly Brush FallbackLabelBrush = new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB5));

    private readonly Image _image;
    private readonly TextBlock _fallback;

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
            Visibility = Visibility.Collapsed,
        };
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);

        _fallback = new TextBlock
        {
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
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
            _image.Source = null;
            _image.Visibility = Visibility.Collapsed;
            _fallback.Visibility = Visibility.Collapsed;
        };
    }

    private async Task LoadAsync()
    {
        _image.Visibility = Visibility.Collapsed;
        _fallback.Visibility = Visibility.Collapsed;
        _image.Source = null;

        var loader = ChatImageLoader.Current;
        if (loader is null)
        {
            ShowAliasFallback();
            return;
        }

        foreach (var candidate in GetCandidateUrls())
        {
            var bitmap = await loader.GetEmojiBitmapAsync(candidate).ConfigureAwait(true);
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
        if (string.IsNullOrWhiteSpace(glyph) || ColoredEmojiPreview.IsEmojiGrapheme(glyph))
        {
            return;
        }

        _fallback.Text = glyph;
        _fallback.Visibility = Visibility.Visible;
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