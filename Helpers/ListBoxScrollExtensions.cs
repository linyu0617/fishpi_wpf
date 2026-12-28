using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FishPi.Desktop.Helpers;

public static class ListBoxScrollExtensions
{
    public static void ScrollChatToEnd(this ListBox listBox)
    {
        if (listBox.Items.Count == 0)
        {
            return;
        }

        var last = listBox.Items[^1];
        listBox.UpdateLayout();
        listBox.ScrollIntoView(last);

        if (FindChild<ScrollViewer>(listBox) is { } scrollViewer)
        {
            scrollViewer.UpdateLayout();
            scrollViewer.ScrollToVerticalOffset(scrollViewer.ScrollableHeight);
        }
    }

    private static T? FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                return match;
            }

            var nested = FindChild<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }
}