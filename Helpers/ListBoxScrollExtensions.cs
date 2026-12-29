using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace FishPi.Desktop.Helpers;

public static class ListBoxScrollExtensions
{
    public static void ScrollChatToEnd(this ListBox listBox)
    {
        if (listBox.Items.Count == 0)
        {
            return;
        }

        listBox.ApplyTemplate();
        var last = listBox.Items[^1];
        listBox.UpdateLayout();
        listBox.ScrollIntoView(last);

        if (GetScrollViewer(listBox) is { } scrollViewer)
        {
            scrollViewer.UpdateLayout();
            scrollViewer.ScrollToVerticalOffset(scrollViewer.ScrollableHeight);
        }
    }

    public static void ScheduleScrollChatToEnd(this ListBox listBox, Dispatcher dispatcher)
    {
        static void Scroll(ListBox target) => target.ScrollChatToEnd();

        dispatcher.BeginInvoke(Scroll, DispatcherPriority.Loaded, listBox);
        dispatcher.BeginInvoke(Scroll, DispatcherPriority.ApplicationIdle, listBox);
        dispatcher.BeginInvoke(Scroll, DispatcherPriority.ContextIdle, listBox);
    }

    public static ScrollViewer? GetScrollViewer(ListBox listBox)
    {
        if (listBox.Template?.FindName("ScrollHost", listBox) is ScrollViewer named)
        {
            return named;
        }

        return FindChild<ScrollViewer>(listBox);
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