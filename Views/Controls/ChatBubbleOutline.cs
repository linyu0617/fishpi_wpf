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

    private const double CornerRadius = 12;
    private static readonly Thickness ContentPadding = new(12, 10, 12, 10);

    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is null)
        {
            return new Size(0, 0);
        }

        var innerWidth = double.IsPositiveInfinity(constraint.Width)
            ? double.PositiveInfinity
            : Math.Max(0, constraint.Width - ContentPadding.Left - ContentPadding.Right);
        var innerHeight = double.IsPositiveInfinity(constraint.Height)
            ? double.PositiveInfinity
            : Math.Max(0, constraint.Height - ContentPadding.Top - ContentPadding.Bottom);

        Child.Measure(new Size(innerWidth, innerHeight));
        return new Size(
            Child.DesiredSize.Width + ContentPadding.Left + ContentPadding.Right,
            Child.DesiredSize.Height + ContentPadding.Top + ContentPadding.Bottom);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child is not null)
        {
            Child.Arrange(new Rect(
                ContentPadding.Left,
                ContentPadding.Top,
                Math.Max(0, arrangeSize.Width - ContentPadding.Left - ContentPadding.Right),
                Math.Max(0, arrangeSize.Height - ContentPadding.Top - ContentPadding.Bottom)));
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