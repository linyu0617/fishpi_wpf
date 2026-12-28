using CommunityToolkit.Mvvm.ComponentModel;

namespace FishPi.Desktop.ViewModels;

public sealed partial class MainNavItemViewModel : ObservableObject
{
    public MainNavItemViewModel(string label, string iconPackPath)
    {
        Label = label;
        IconPackPath = iconPackPath;
    }

    public string Label { get; }

    /// <summary>pack 路径，例如 /Common/Image/Nav/NavMessage.png</summary>
    public string IconPackPath { get; }

    [ObservableProperty]
    private bool _isSelected;
}