using System.Windows;
using System.Windows.Controls;

namespace FishPi.Desktop.ViewModels;

public sealed class ComposerEmojiPickItemTemplateSelector : DataTemplateSelector
{
    public DataTemplate? AliasTemplate { get; set; }

    public DataTemplate? ImageTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is ComposerEmojiPickItemViewModel pick)
        {
            return pick.IsImage ? ImageTemplate : AliasTemplate;
        }

        return base.SelectTemplate(item, container);
    }
}