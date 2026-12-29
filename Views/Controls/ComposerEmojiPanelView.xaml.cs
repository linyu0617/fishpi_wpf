using System.Windows;
using System.Windows.Controls;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views.Controls;

public partial class ComposerEmojiPanelView : UserControl
{
    private ComposerEmojiPanelViewModel? _subscribedViewModel;

    public ComposerEmojiPanelView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => WireViewModel();
    }

    public event EventHandler<string>? InsertMarkdown;

    private void WireViewModel()
    {
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.InsertMarkdownRequested -= OnInsertMarkdownRequested;
        }

        _subscribedViewModel = DataContext as ComposerEmojiPanelViewModel;
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.InsertMarkdownRequested += OnInsertMarkdownRequested;
        }
    }

    private void OnInsertMarkdownRequested(string markdown) => InsertMarkdown?.Invoke(this, markdown);
}