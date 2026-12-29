using CommunityToolkit.Mvvm.ComponentModel;

namespace FishPi.Desktop.ViewModels;

public partial class UserGuideNavEntryViewModel : ObservableObject
{
    public bool IsModuleHeader { get; init; }

    public string Label { get; init; } = string.Empty;

    public string? SectionKey { get; init; }

    [ObservableProperty]
    private bool _isActive;

    public static UserGuideNavEntryViewModel Header(string moduleTitle) =>
        new() { IsModuleHeader = true, Label = moduleTitle };

    public static UserGuideNavEntryViewModel Link(UserGuideSectionViewModel section) =>
        new()
        {
            IsModuleHeader = false,
            Label = section.Title,
            SectionKey = section.SectionKey,
        };
}