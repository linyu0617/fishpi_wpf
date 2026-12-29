using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views.Controls;

public partial class UserGuideView : UserControl
{
    private UserGuideViewModel? _subscribedVm;

    public UserGuideView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_subscribedVm is not null)
        {
            _subscribedVm.ScrollToSectionRequested -= OnScrollToSectionRequested;
        }

        _subscribedVm = e.NewValue as UserGuideViewModel;
        if (_subscribedVm is not null)
        {
            _subscribedVm.ScrollToSectionRequested += OnScrollToSectionRequested;
        }
    }

    private void OnScrollToSectionRequested(string sectionKey)
    {
        void Scroll()
        {
            foreach (var item in GuideSectionsHost.Items)
            {
                if (item is not UserGuideSectionViewModel section
                    || !string.Equals(section.SectionKey, sectionKey, StringComparison.Ordinal))
                {
                    continue;
                }

                if (GuideSectionsHost.ItemContainerGenerator.ContainerFromItem(item) is FrameworkElement container)
                {
                    container.BringIntoView();
                    return;
                }
            }
        }

        if (GuideSectionsHost.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
        {
            void OnStatusChanged(object? sender, EventArgs args)
            {
                if (GuideSectionsHost.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated)
                {
                    return;
                }

                GuideSectionsHost.ItemContainerGenerator.StatusChanged -= OnStatusChanged;
                Scroll();
            }

            GuideSectionsHost.ItemContainerGenerator.StatusChanged += OnStatusChanged;
            Dispatcher.BeginInvoke(Scroll, DispatcherPriority.Loaded);
            return;
        }

        Scroll();
    }
}