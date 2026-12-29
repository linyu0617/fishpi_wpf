using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FishPi.Desktop.Services.Media;

namespace FishPi.Desktop.Views.Controls;

public sealed class RemoteUserAvatar : Grid
{
    public static readonly DependencyProperty ImageUrlProperty =
        DependencyProperty.Register(
            nameof(ImageUrl),
            typeof(string),
            typeof(RemoteUserAvatar),
            new PropertyMetadata(null, OnVisualChanged));

    public static readonly DependencyProperty FallbackInitialProperty =
        DependencyProperty.Register(
            nameof(FallbackInitial),
            typeof(string),
            typeof(RemoteUserAvatar),
            new PropertyMetadata("?", OnVisualChanged));

    public static readonly DependencyProperty FallbackBackgroundProperty =
        DependencyProperty.Register(
            nameof(FallbackBackground),
            typeof(string),
            typeof(RemoteUserAvatar),
            new PropertyMetadata("#FF3A3B40", OnVisualChanged));

    public static readonly DependencyProperty IsRoundedSquareProperty =
        DependencyProperty.Register(
            nameof(IsRoundedSquare),
            typeof(bool),
            typeof(RemoteUserAvatar),
            new PropertyMetadata(false, OnVisualChanged));

    private readonly Border _background;
    private readonly Image _image;
    private readonly TextBlock _initial;

    public string? ImageUrl
    {
        get => (string?)GetValue(ImageUrlProperty);
        set => SetValue(ImageUrlProperty, value);
    }

    public string FallbackInitial
    {
        get => (string?)GetValue(FallbackInitialProperty) ?? "?";
        set => SetValue(FallbackInitialProperty, value);
    }

    public string FallbackBackground
    {
        get => (string?)GetValue(FallbackBackgroundProperty) ?? "#FF3A3B40";
        set => SetValue(FallbackBackgroundProperty, value);
    }

    public bool IsRoundedSquare
    {
        get => (bool)GetValue(IsRoundedSquareProperty);
        set => SetValue(IsRoundedSquareProperty, value);
    }

    public RemoteUserAvatar()
    {
        Width = 32;
        Height = 32;

        _background = new Border();

        _initial = new TextBlock
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(0xE5, 0xE5, 0xEA)),
        };

        _image = new Image
        {
            Stretch = Stretch.UniformToFill,
            Visibility = Visibility.Collapsed,
        };
        _image.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);

        Children.Add(_background);
        Children.Add(_initial);
        Children.Add(_image);

        SizeChanged += (_, _) => ApplyClip();
        Loaded += (_, _) =>
        {
            ApplyFallbackBackground();
            ApplyClip();
            _ = LoadAsync();
        };
        Unloaded += (_, _) =>
        {
            _image.Source = null;
            _image.Visibility = Visibility.Collapsed;
            _initial.Visibility = Visibility.Visible;
        };
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RemoteUserAvatar avatar)
        {
            avatar.ApplyFallbackBackground();
            avatar.ApplyClip();
            avatar._initial.Text = avatar.FormatFallbackText();
            _ = avatar.LoadAsync();
        }
    }

    private void ApplyFallbackBackground()
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(FallbackBackground)!;
            _background.Background = new SolidColorBrush(color);
        }
        catch
        {
            _background.Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x3B, 0x40));
        }
    }

    private void ApplyClip()
    {
        var w = ActualWidth > 0 ? ActualWidth : Width;
        var h = ActualHeight > 0 ? ActualHeight : Height;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        if (IsRoundedSquare)
        {
            var radius = Math.Min(8, Math.Min(w, h) / 2);
            Clip = new RectangleGeometry(new Rect(0, 0, w, h), radius, radius);
            return;
        }

        Clip = new EllipseGeometry(new Point(w / 2, h / 2), w / 2, h / 2);
    }

    private string FormatFallbackText()
    {
        var initial = string.IsNullOrWhiteSpace(FallbackInitial) ? "?" : FallbackInitial.Trim();
        if (initial.Length == 0)
        {
            return "?";
        }

        var showTwo = (ActualWidth >= 38 || Width >= 38) && initial.Length >= 2;
        return showTwo ? initial[..2] : initial[..1];
    }

    private async Task LoadAsync()
    {
        var url = ImageUrl;
        _initial.Text = FormatFallbackText();

        if (string.IsNullOrWhiteSpace(url))
        {
            _image.Source = null;
            _image.Visibility = Visibility.Collapsed;
            _initial.Visibility = Visibility.Visible;
            return;
        }

        var loader = ChatImageLoader.Current;
        if (loader is null)
        {
            return;
        }

        var bitmap = await loader.GetEmojiBitmapAsync(url).ConfigureAwait(true);
        if (!string.Equals(ImageUrl, url, StringComparison.Ordinal))
        {
            return;
        }

        if (bitmap is null)
        {
            _image.Source = null;
            _image.Visibility = Visibility.Collapsed;
            _initial.Visibility = Visibility.Visible;
            return;
        }

        _image.Source = bitmap;
        _image.Visibility = Visibility.Visible;
        _initial.Visibility = Visibility.Collapsed;
    }
}