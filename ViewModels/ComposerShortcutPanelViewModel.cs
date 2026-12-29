using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Services.Http;

namespace FishPi.Desktop.ViewModels;

public partial class ComposerShortcutPanelViewModel : ObservableObject
{
    private static readonly string[] CatalogOrder = ["rob", "red-packet", "daily-beg"];

    private readonly CookieSessionStore _cookieSessionStore;
    private readonly AuthSession _authSession;
    private readonly IReadOnlyDictionary<string, ComposerFeatureItemViewModel> _featureCatalog;
    private Func<bool>? _canSendShortcut;
    private Func<string, Task>? _sendShortcutAsync;

    public ComposerShortcutPanelViewModel(CookieSessionStore cookieSessionStore, AuthSession authSession)
    {
        _cookieSessionStore = cookieSessionStore;
        _authSession = authSession;
        _featureCatalog = BuildFeatureCatalog();

        DisplayedFeatures.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasDisplayedFeatures));
        ApplySavedLayout();
    }

    public ObservableCollection<ComposerFeatureItemViewModel> DisplayedFeatures { get; } = new();

    public ObservableCollection<ComposerFeatureItemViewModel> HiddenFeatures { get; } = new();

    public bool HasDisplayedFeatures => DisplayedFeatures.Count > 0;

    [ObservableProperty]
    private bool _isManageMode;

    public string ManageButtonText => IsManageMode ? "完成" : "管理";

    partial void OnIsManageModeChanged(bool value)
    {
        OnPropertyChanged(nameof(ManageButtonText));
        ActivateFeatureCommand.NotifyCanExecuteChanged();
    }

    public void BindShortcutSending(Func<bool> canSend, Func<string, Task> sendAsync)
    {
        _canSendShortcut = canSend;
        _sendShortcutAsync = sendAsync;
        ActivateFeatureCommand.NotifyCanExecuteChanged();
    }

    public void NotifyShortcutSendGateChanged() => ActivateFeatureCommand.NotifyCanExecuteChanged();

    [RelayCommand(CanExecute = nameof(CanActivateFeature))]
    private async Task ActivateFeatureAsync(ComposerFeatureItemViewModel? item)
    {
        if (item is null || _sendShortcutAsync is null)
        {
            return;
        }

        var text = ComposerShortcutMessages.Format(item.Id);
        if (text is null)
        {
            return;
        }

        await _sendShortcutAsync(text).ConfigureAwait(true);
    }

    private bool CanActivateFeature(ComposerFeatureItemViewModel? item) =>
        item is not null && !IsManageMode && (_canSendShortcut?.Invoke() ?? true);

    [RelayCommand]
    private void ToggleManageMode()
    {
        if (IsManageMode)
        {
            SaveLayout();
        }

        IsManageMode = !IsManageMode;
    }

    [RelayCommand]
    private void MoveToHidden(ComposerFeatureItemViewModel? item)
    {
        if (item is null || !DisplayedFeatures.Contains(item))
        {
            return;
        }

        DisplayedFeatures.Remove(item);
        HiddenFeatures.Add(item);
    }

    [RelayCommand]
    private void MoveToDisplayed(ComposerFeatureItemViewModel? item)
    {
        if (item is null || !HiddenFeatures.Contains(item))
        {
            return;
        }

        HiddenFeatures.Remove(item);
        DisplayedFeatures.Add(item);
    }

    private void ApplySavedLayout()
    {
        var saved = _cookieSessionStore.LoadComposerShortcutLayout(_authSession.DisplayUserName);
        ApplyLayout(saved?.DisplayedFeatureIds);
    }

    private void ApplyLayout(IReadOnlyList<string>? displayedFeatureIds)
    {
        DisplayedFeatures.Clear();
        HiddenFeatures.Clear();

        var displayedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (displayedFeatureIds is not null)
        {
            foreach (var id in displayedFeatureIds)
            {
                if (string.IsNullOrWhiteSpace(id) || !_featureCatalog.TryGetValue(id, out var feature))
                {
                    continue;
                }

                if (displayedSet.Add(id))
                {
                    DisplayedFeatures.Add(feature);
                }
            }
        }

        foreach (var id in CatalogOrder)
        {
            if (displayedSet.Contains(id) || !_featureCatalog.TryGetValue(id, out var feature))
            {
                continue;
            }

            HiddenFeatures.Add(feature);
        }
    }

    private void SaveLayout()
    {
        var layout = new LocalComposerShortcutLayout
        {
            DisplayedFeatureIds = DisplayedFeatures.Select(static feature => feature.Id).ToList(),
        };

        _cookieSessionStore.SaveComposerShortcutLayout(_authSession.DisplayUserName, layout);
    }

    private static IReadOnlyDictionary<string, ComposerFeatureItemViewModel> BuildFeatureCatalog() =>
        new Dictionary<string, ComposerFeatureItemViewModel>(StringComparer.OrdinalIgnoreCase)
        {
            ["rob"] = new ComposerFeatureItemViewModel("rob", "去打劫", "/Common/Image/ShortcutFeatures/Rob.png"),
            ["red-packet"] = new ComposerFeatureItemViewModel("red-packet", "来个红包", "/Common/Image/ShortcutFeatures/RedPacket.png"),
            ["daily-beg"] = new ComposerFeatureItemViewModel("daily-beg", "每日乞讨", "/Common/Image/ShortcutFeatures/DailyBeg.png"),
        };
}