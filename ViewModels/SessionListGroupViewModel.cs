using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FishPi.Desktop.ViewModels;

public partial class SessionListGroupViewModel : ObservableObject
{
    private bool _itemsHooked;

    public SessionListGroupViewModel(string title, bool isExpanded = true)
    {
        Title = title;
        _isExpanded = isExpanded;
    }

    public string Title { get; }

    public ObservableCollection<SessionListItemViewModel> Items { get; } = new();

    [ObservableProperty]
    private bool _isExpanded;

    public bool ShowEmptyPlaceholder => IsExpanded && Items.Count == 0;

    public void EnsureItemsHooked()
    {
        if (_itemsHooked)
        {
            return;
        }

        _itemsHooked = true;
        Items.CollectionChanged += OnItemsCollectionChanged;
    }

    partial void OnIsExpandedChanged(bool value) => OnPropertyChanged(nameof(ShowEmptyPlaceholder));

    [RelayCommand]
    private void ToggleExpanded() => IsExpanded = !IsExpanded;

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(ShowEmptyPlaceholder));
}