using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views.Controls;

/// <summary>单段文本（纯文本 / @ / 链接）。</summary>
public sealed class ChatMessageInlineTextSegment : TextBlock
{
    private static readonly Brush MentionLinkBrush = new SolidColorBrush(Color.FromRgb(0x00, 0x86, 0xFF));

    public static readonly DependencyProperty SegmentProperty =
        DependencyProperty.Register(
            nameof(Segment),
            typeof(ChatMessageSegment),
            typeof(ChatMessageInlineTextSegment),
            new PropertyMetadata(null, OnSegmentChanged));

    public ChatMessageSegment? Segment
    {
        get => (ChatMessageSegment?)GetValue(SegmentProperty);
        set => SetValue(SegmentProperty, value);
    }

    public ChatMessageInlineTextSegment()
    {
        FontSize = 14;
        LineHeight = 22;
        Foreground = new SolidColorBrush(Color.FromRgb(0xE8, 0xE8, 0xE9));
        TextWrapping = TextWrapping.Wrap;
        VerticalAlignment = VerticalAlignment.Center;
        Loaded += (_, _) => ApplySegment();
    }

    private static void OnSegmentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ChatMessageInlineTextSegment)d).ApplySegment();

    private void ApplySegment()
    {
        Inlines.Clear();
        var seg = Segment ?? DataContext as ChatMessageSegment;
        if (seg is null)
        {
            return;
        }

        switch (seg.Kind)
        {
            case ChatMessageSegmentKind.Mention:
                Inlines.Add(new Run(seg.Text) { Foreground = MentionLinkBrush });
                break;
            case ChatMessageSegmentKind.BreezemoonLink:
            {
                var label = "「清风明月」";
                if (!string.IsNullOrWhiteSpace(seg.Text) && !seg.Text.Contains("清风明月", StringComparison.Ordinal))
                {
                    label += $" {seg.Text}";
                }

                if (Uri.TryCreate(seg.NavigateUri, UriKind.Absolute, out var breezeUri))
                {
                    AddLinkInline(label, breezeUri);
                }
                else
                {
                    Inlines.Add(new Run(label) { Foreground = MentionLinkBrush });
                }

                break;
            }
            case ChatMessageSegmentKind.Link:
                if (Uri.TryCreate(seg.NavigateUri, UriKind.Absolute, out var uri))
                {
                    AddLinkInline(seg.Text, uri);
                }
                else
                {
                    Inlines.Add(new Run(seg.Text));
                }

                break;
            default:
                Inlines.Add(new Run(seg.Text));
                break;
        }
    }

    private void AddLinkInline(string text, Uri uri)
    {
        var link = new Hyperlink(new Run(text))
        {
            NavigateUri = uri,
            Foreground = MentionLinkBrush,
            TextDecorations = null,
        };
        link.RequestNavigate += (_, args) =>
        {
            try
            {
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo(args.Uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch
            {
                // ignore
            }
        };
        Inlines.Add(link);
    }
}