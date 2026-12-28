using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace FishPi.Desktop.Views.Controls;

/// <summary>
/// 仿钉钉聊天区平铺防盗水印：「钉钉」与「姓名 + 手机尾号」交错排布。
/// </summary>
public sealed class ChatAntiTheftWatermark : FrameworkElement
{
    /// <summary>单元水平间距（棋盘格，无砖砌错行）。</summary>
    private const double CellWidth = 178;
    /// <summary>单元垂直间距。</summary>
    private const double CellHeight = 76;
    private const double LabelAngle = -14;
    private const double UserLabelFontSize = 13;
    private const double DingTalkFontSize = UserLabelFontSize + 1;

    public static readonly DependencyProperty DisplayNameProperty =
        DependencyProperty.Register(
            nameof(DisplayName),
            typeof(string),
            typeof(ChatAntiTheftWatermark),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PhoneTailProperty =
        DependencyProperty.Register(
            nameof(PhoneTail),
            typeof(string),
            typeof(ChatAntiTheftWatermark),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public string DisplayName
    {
        get => (string)GetValue(DisplayNameProperty);
        set => SetValue(DisplayNameProperty, value);
    }

    public string PhoneTail
    {
        get => (string)GetValue(PhoneTailProperty);
        set => SetValue(PhoneTailProperty, value);
    }

    public ChatAntiTheftWatermark()
    {
        IsHitTestVisible = false;
        Focusable = false;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var labelBrush = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255));
        labelBrush.Freeze();

        var typeface = new Typeface(
            new FontFamily("Microsoft YaHei UI, Segoe UI"),
            FontStyles.Normal,
            FontWeights.Normal,
            FontStretches.Normal);

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var userLabel = BuildUserLabel();

        // 棋盘格：用户名格四向邻格均为「钉钉」，反之亦然（(row+col)%2 交替）。
        var row = 0;
        for (var y = -CellHeight; y < ActualHeight + CellHeight; y += CellHeight)
        {
            var col = 0;
            for (var x = -CellWidth; x < ActualWidth + CellWidth; x += CellWidth)
            {
                var useDingTalk = (row + col) % 2 == 0;
                var text = useDingTalk ? "钉钉" : userLabel;
                DrawLabel(
                    drawingContext,
                    text,
                    x + CellWidth * 0.5,
                    y + CellHeight * 0.5,
                    typeface,
                    pixelsPerDip,
                    labelBrush,
                    useDingTalk ? DingTalkFontSize : UserLabelFontSize);
                col++;
            }

            row++;
        }
    }

    private string BuildUserLabel()
    {
        var name = string.IsNullOrWhiteSpace(DisplayName) ? "用户" : DisplayName.Trim();
        if (string.IsNullOrWhiteSpace(PhoneTail))
        {
            return name;
        }

        return $"{name}\n{PhoneTail.Trim()}";
    }

    private static void DrawLabel(
        DrawingContext dc,
        string text,
        double centerX,
        double centerY,
        Typeface typeface,
        double pixelsPerDip,
        Brush brush,
        double fontSize)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            brush,
            pixelsPerDip);

        dc.PushTransform(new TranslateTransform(centerX, centerY));
        dc.PushTransform(new RotateTransform(LabelAngle));
        dc.DrawText(formatted, new Point(-formatted.Width * 0.5, -formatted.Height * 0.5));
        dc.Pop();
        dc.Pop();
    }
}