using CommunityToolkit.Mvvm.ComponentModel;

namespace FishPi.Desktop.ViewModels;

public sealed partial class MainNavItemViewModel : ObservableObject
{
    public MainNavItemViewModel(string label, string iconPackPath, string? navId = null)
    {
        Label = label;
        IconPackPath = iconPackPath;
        NavId = navId ?? label;
    }

    public string Label { get; }

    public string NavId { get; }

    /// <summary>pack 路径，例如 /Common/Image/Nav/NavMessage.png</summary>
    public string IconPackPath { get; }

    [ObservableProperty]
    private bool _isSelected;
}