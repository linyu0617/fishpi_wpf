using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FishPi.Desktop.Helpers;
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

        if (segment.Kind == ChatMessageSegmentKind.Emoji)
        {
            var imageUrl = segment.NavigateUri;
            if (string.IsNullOrWhiteSpace(imageUrl) && !string.IsNullOrWhiteSpace(segment.Text))
            {
                imageUrl = ColoredEmojiPreview.TryGetTwemojiUrl(segment.Text);
            }

            var glyph = segment.Text;
            if (ColoredEmojiPreview.IsEmojiGrapheme(glyph))
            {
                // keep unicode glyph
            }
            else if (!string.IsNullOrWhiteSpace(glyph) &&
                     glyph.StartsWith(':') &&
                     glyph.EndsWith(':') &&
                     EmojiAliasResolver.TryResolve(glyph[1..^1], out _, out var resolved))
            {
                glyph = resolved;
            }

            Content = new ChatInlineEmojiChip
            {
                ImageUrl = imageUrl,
                FallbackGlyph = glyph,
                Margin = new Thickness(0, 0, 1, 0),
            };

            return;
        }

        Content = new ChatMessageInlineTextSegment { Segment = segment };
    }
}