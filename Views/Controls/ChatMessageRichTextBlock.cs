using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views.Controls;

public sealed class ChatMessageRichTextBlock : TextBlock
{
    public static readonly DependencyProperty SegmentsProperty =
        DependencyProperty.Register(
            nameof(Segments),
            typeof(IEnumerable<ChatMessageSegment>),
            typeof(ChatMessageRichTextBlock),
            new PropertyMetadata(null, OnSegmentsChanged));

    public IEnumerable<ChatMessageSegment>? Segments
    {
        get => (IEnumerable<ChatMessageSegment>?)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    public ChatMessageRichTextBlock()
    {
        Loaded += (_, _) => RebuildInlines();
        DataContextChanged += (_, _) => RebuildInlines();
    }

    private static void OnSegmentsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ChatMessageRichTextBlock)d).RebuildInlines();

    private void RebuildInlines()
    {
        Inlines.Clear();
        IEnumerable<ChatMessageSegment>? segments = Segments;
        if (segments is null && DataContext is ChatMessageItemViewModel vm)
        {
            segments = vm.Segments;
        }

        if (segments is null)
        {
            return;
        }

        foreach (var seg in segments)
        {
            switch (seg.Kind)
            {
                case ChatMessageSegmentKind.Mention:
                    Inlines.Add(new Run(seg.Text)
                    {
                        Foreground = new SolidColorBrush(Color.FromRgb(0x4D, 0xA3, 0xFF)),
                    });
                    break;
                case ChatMessageSegmentKind.BreezemoonLink:
                    Inlines.Add(new Run("「清风明月」")
                    {
                        Foreground = new SolidColorBrush(Color.FromRgb(0x7E, 0xC6, 0x8B)),
                    });
                    if (!string.IsNullOrWhiteSpace(seg.Text) &&
                        !seg.Text.Contains("清风明月", StringComparison.Ordinal))
                    {
                        Inlines.Add(new Run($" {seg.Text}")
                        {
                            Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0xB0, 0xB5)),
                        });
                    }
                    break;
                case ChatMessageSegmentKind.Link:
                    if (Uri.TryCreate(seg.NavigateUri, UriKind.Absolute, out var uri))
                    {
                        var link = new Hyperlink(new Run(seg.Text))
                        {
                            NavigateUri = uri,
                            Foreground = new SolidColorBrush(Color.FromRgb(0x4D, 0xA3, 0xFF)),
                        };
                        link.RequestNavigate += (_, args) =>
                        {
                            try
                            {
                                System.Diagnostics.Process.Start(
                                    new System.Diagnostics.ProcessStartInfo(args.Uri.AbsoluteUri)
                                    {
                                        UseShellExecute = true,
                                    });
                            }
                            catch
                            {
                                // 忽略无法打开的外链。
                            }
                        };
                        Inlines.Add(link);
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
    }
}