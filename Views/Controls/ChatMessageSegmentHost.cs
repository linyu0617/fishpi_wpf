using System.Windows;
using System.Windows.Controls;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views.Controls;

public sealed class ChatMessageSegmentHost : ContentControl
{
    public static readonly DependencyProperty SegmentProperty =
        DependencyProperty.Register(
            nameof(Segment),
            typeof(ChatMessageSegment),
            typeof(ChatMessageSegmentHost),
            new PropertyMetadata(null, (d, e) =>
            {
                if (e.NewValue is ChatMessageSegment segment)
                {
                    ((ChatMessageSegmentHost)d).ApplySegment(segment);
                }
            }));

    public ChatMessageSegment? Segment
    {
        get => (ChatMessageSegment?)GetValue(SegmentProperty);
        set => SetValue(SegmentProperty, value);
    }

    private void ApplySegment(ChatMessageSegment segment)
    {
        if (segment.Kind == ChatMessageSegmentKind.Image)
        {
            Content = new ChatMessageImageThumbnail { ImageUrl = segment.NavigateUri };
            return;
        }

        Content = new ChatMessageInlineTextSegment { Segment = segment };
    }
}