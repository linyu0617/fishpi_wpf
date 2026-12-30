using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.Views.Controls;

public partial class RpsGestureIcon : UserControl
{
    public static readonly DependencyProperty GestureProperty = DependencyProperty.Register(
        nameof(Gesture),
        typeof(int?),
        typeof(RpsGestureIcon),
        new PropertyMetadata(null, OnVisualChanged));

    public static readonly DependencyProperty IconFillProperty = DependencyProperty.Register(
        nameof(IconFill),
        typeof(Brush),
        typeof(RpsGestureIcon),
        new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8)), OnVisualChanged));

    public RpsGestureIcon()
    {
        InitializeComponent();
        Refresh();
    }

    public int? Gesture
    {
        get => (int?)GetValue(GestureProperty);
        set => SetValue(GestureProperty, value);
    }

    public Brush IconFill
    {
        get => (Brush)GetValue(IconFillProperty);
        set => SetValue(IconFillProperty, value);
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RpsGestureIcon icon)
        {
            icon.Refresh();
        }
    }

    private void Refresh()
    {
        if (VectorPath is null || OverrideImage is null || FallbackText is null)
        {
            return;
        }

        VectorPath.Fill = IconFill;
        FallbackText.Foreground = IconFill;

        if (Gesture is not int gesture || !RedPacketRules.IsValidGesture(gesture))
        {
            OverrideImage.Visibility = Visibility.Collapsed;
            VectorPath.Visibility = Visibility.Collapsed;
            FallbackText.Visibility = Visibility.Visible;
            return;
        }

        var overrideImage = RpsGestureIconSource.TryLoadOverride(gesture);
        if (overrideImage is not null)
        {
            OverrideImage.Source = overrideImage;
            OverrideImage.Visibility = Visibility.Visible;
            VectorPath.Visibility = Visibility.Collapsed;
            FallbackText.Visibility = Visibility.Collapsed;
            return;
        }

        VectorPath.Data = RpsGestureIconSource.Vector(gesture);
        VectorPath.Visibility = Visibility.Visible;
        OverrideImage.Visibility = Visibility.Collapsed;
        FallbackText.Visibility = Visibility.Collapsed;
    }
}
