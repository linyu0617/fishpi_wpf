using System.Windows;
using System.Windows.Controls;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views.Controls;

public sealed class MessageBubbleTemplateSelector : DataTemplateSelector
{
    public DataTemplate? ChatTemplate { get; set; }

    public DataTemplate? FeatureTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is ChatMessageItemViewModel message && message.BubbleKind == MessageBubbleKind.Feature)
        {
            return FeatureTemplate ?? ChatTemplate;
        }

        return ChatTemplate;
    }
}