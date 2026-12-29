using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.ViewModels;

public partial class UserGuideViewModel : ObservableObject
{
    public UserGuideViewModel()
    {
        Sections = new ObservableCollection<UserGuideSectionViewModel>(UserGuideCatalog.BuildSections());
        foreach (var section in Sections)
        {
            var moduleTitle = section.ModuleTitle;
            if (!string.Equals(_lastModule, moduleTitle, StringComparison.Ordinal))
            {
                NavEntries.Add(UserGuideNavEntryViewModel.Header(moduleTitle));
                _lastModule = moduleTitle;
            }

            NavEntries.Add(UserGuideNavEntryViewModel.Link(section));
        }
    }

    private string? _lastModule;

    public ObservableCollection<UserGuideSectionViewModel> Sections { get; }

    public ObservableCollection<UserGuideNavEntryViewModel> NavEntries { get; } = new();

    [ObservableProperty]
    private string? _activeSectionKey;

    public event Action<string>? ScrollToSectionRequested;

    [RelayCommand]
    private void NavigateToSection(UserGuideNavEntryViewModel? entry)
    {
        if (entry is null || entry.IsModuleHeader || string.IsNullOrWhiteSpace(entry.SectionKey))
        {
            return;
        }

        ActiveSectionKey = entry.SectionKey;
        UpdateNavActiveState(entry.SectionKey);
        ScrollToSectionRequested?.Invoke(entry.SectionKey);
    }

    private void UpdateNavActiveState(string? sectionKey)
    {
        foreach (var nav in NavEntries)
        {
            nav.IsActive = !nav.IsModuleHeader
                           && !string.IsNullOrWhiteSpace(sectionKey)
                           && string.Equals(nav.SectionKey, sectionKey, StringComparison.Ordinal);
        }
    }
}