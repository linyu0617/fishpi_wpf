using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FishPi.Desktop.Views.Controls;

/// <summary>圆角矩形聊天气泡背景。</summary>
public sealed class ChatBubbleOutline : Decorator
{
    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(
            nameof(Fill),
            typeof(Brush),
            typeof(ChatBubbleOutline),
            new FrameworkPropertyMetadata(
                new SolidColorBrush(Color.FromRgb(0x20, 0x23, 0x28)),
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ContentPaddingProperty =
        DependencyProperty.Register(
            nameof(ContentPadding),
            typeof(Thickness),
            typeof(ChatBubbleOutline),
            new FrameworkPropertyMetadata(
                new Thickness(12, 10, 12, 10),
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

    private const double CornerRadius = 12;

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    public Thickness ContentPadding
    {
        get => (Thickness)GetValue(ContentPaddingProperty);
        set => SetValue(ContentPaddingProperty, value);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is null)
        {
            return new Size(0, 0);
        }

        var padding = ContentPadding;
        var innerWidth = double.IsPositiveInfinity(constraint.Width)
            ? double.PositiveInfinity
            : Math.Max(0, constraint.Width - padding.Left - padding.Right);
        var innerHeight = double.IsPositiveInfinity(constraint.Height)
            ? double.PositiveInfinity
            : Math.Max(0, constraint.Height - padding.Top - padding.Bottom);

        Child.Measure(new Size(innerWidth, innerHeight));
        return new Size(
            Child.DesiredSize.Width + padding.Left + padding.Right,
            Child.DesiredSize.Height + padding.Top + padding.Bottom);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child is not null)
        {
            var padding = ContentPadding;
            Child.Arrange(new Rect(
                padding.Left,
                padding.Top,
                Math.Max(0, arrangeSize.Width - padding.Left - padding.Right),
                Math.Max(0, arrangeSize.Height - padding.Top - padding.Bottom)));
        }

        return arrangeSize;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var geometry = new RectangleGeometry(
            new Rect(0, 0, ActualWidth, ActualHeight),
            CornerRadius,
            CornerRadius);
        geometry.Freeze();
        drawingContext.DrawGeometry(Fill, null, geometry);
    }
}