using System.Windows;
using System.Windows.Controls;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views.Controls;

public partial class ComposerMentionPanelView : UserControl
{
    private ComposerMentionPanelViewModel? _subscribedViewModel;

    public ComposerMentionPanelView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => WireViewModel();
    }

    public event EventHandler<string>? MentionPicked;

    private void WireViewModel()
    {
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.MentionPicked -= OnMentionPicked;
        }

        _subscribedViewModel = DataContext as ComposerMentionPanelViewModel;
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.MentionPicked += OnMentionPicked;
        }
    }

    private void OnMentionPicked(string userName) => MentionPicked?.Invoke(this, userName);
}