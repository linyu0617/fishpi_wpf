using System.Windows;
using System.Windows.Media;

namespace FishPi.Desktop.Helpers;

/// <summary>
/// 将子元素裁剪为圆角矩形，避免内层直角背景盖住外层 Border 的圆角。
/// </summary>
public static class RoundedCornerClip
{
    public static readonly DependencyProperty RadiusProperty =
        DependencyProperty.RegisterAttached(
            "Radius",
            typeof(double),
            typeof(RoundedCornerClip),
            new PropertyMetadata(0d, OnRadiusChanged));

    public static void SetRadius(DependencyObject element, double value) =>
        element.SetValue(RadiusProperty, value);

    public static double GetRadius(DependencyObject element) =>
        (double)element.GetValue(RadiusProperty);

    private static void OnRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
        {
            return;
        }

        element.SizeChanged -= OnSizeChanged;

        if ((double)e.NewValue > 0)
        {
            element.SizeChanged += OnSizeChanged;
            ApplyClip(element);
        }
        else
        {
            element.Clip = null;
        }
    }

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) =>
        ApplyClip((FrameworkElement)sender);

    private static void ApplyClip(FrameworkElement element)
    {
        var radius = GetRadius(element);
        if (radius <= 0 || element.ActualWidth <= 0 || element.ActualHeight <= 0)
        {
            return;
        }

        element.Clip = new RectangleGeometry(
            new Rect(0, 0, element.ActualWidth, element.ActualHeight),
            radius,
            radius);
    }
}