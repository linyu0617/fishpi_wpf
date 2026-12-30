using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Services.Breezemoon;
using FishPi.Desktop.Services.User;

namespace FishPi.Desktop.ViewModels;

public partial class BreezemoonPanelViewModel : ObservableObject
{
    public const int PageSize = 10;

    private readonly IFishPiBreezemoonService _breezemoonService;
    private readonly IFishPiUserService _userService;
    private readonly Dictionary<string, string> _nicknameByUserName = new(StringComparer.OrdinalIgnoreCase);
    private int _loadGeneration;

    public BreezemoonPanelViewModel(
        IFishPiBreezemoonService breezemoonService,
        IFishPiUserService userService)
    {
        _breezemoonService = breezemoonService;
        _userService = userService;
    }

    public ObservableCollection<BreezemoonItemViewModel> Items { get; } = [];

    [ObservableProperty]
    private string _draftContent = string.Empty;

    [ObservableProperty]
    private int _page = 1;

    [ObservableProperty]
    private int _pageCount;

    [ObservableProperty]
    private bool _hasMore;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isPublishing;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool CanGoPrevious => Page > 1 && !IsLoading;

    public bool CanGoNext => !IsLoading && (HasMore || (PageCount > 0 && Page < PageCount));

    public string PageText => PageCount > 0 ? $"{Page} / {PageCount}" : $"第 {Page} 页";

    public bool CanPublish =>
        !IsPublishing &&
        !string.IsNullOrWhiteSpace(DraftContent) &&
        DraftContent.Trim().Length <= 512;

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    partial void OnDraftContentChanged(string value)
    {
        OnPropertyChanged(nameof(CanPublish));
        PublishCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsPublishingChanged(bool value)
    {
        OnPropertyChanged(nameof(CanPublish));
        PublishCommand.NotifyCanExecuteChanged();
    }

    partial void OnPageChanged(int value) => NotifyPaging();

    partial void OnPageCountChanged(int value) => NotifyPaging();

    partial void OnHasMoreChanged(bool value) => NotifyPaging();

    partial void OnIsLoadingChanged(bool value)
    {
        NotifyPaging();
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        PublishCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    public Task LoadAsync() => LoadPageAsync(1);

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousPageAsync() => LoadPageAsync(Page - 1);

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPageAsync() => LoadPageAsync(Page + 1);

    [RelayCommand(CanExecute = nameof(CanPublish))]
    public async Task PublishAsync()
    {
        if (!CanPublish)
        {
            return;
        }

        IsPublishing = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            var result = await _breezemoonService
                .PublishAsync(DraftContent.Trim(), Guid.NewGuid().ToString("N"))
                .ConfigureAwait(true);
            if (!result.Success)
            {
                ErrorMessage = result.ErrorMessage ?? "发布清风明月失败。";
                return;
            }

            DraftContent = string.Empty;
            StatusMessage = "已发布";
            await LoadPageAsync(1).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsPublishing = false;
        }
    }

    public async Task LoadPageAsync(int page)
    {
        var generation = ++_loadGeneration;
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            var result = await _breezemoonService
                .GetListAsync(page, PageSize)
                .ConfigureAwait(true);
            if (generation != _loadGeneration)
            {
                return;
            }

            if (!result.Success)
            {
                ErrorMessage = result.ErrorMessage ?? "读取清风明月失败。";
                Items.Clear();
                return;
            }

            Page = result.Page;
            PageCount = result.PageCount;
            HasMore = result.HasMore;
            Items.Clear();
            foreach (var dto in result.Items)
            {
                var item = new BreezemoonItemViewModel(dto);
                if (!item.HasDistinctNickname &&
                    _nicknameByUserName.TryGetValue(item.UserName, out var cached))
                {
                    item.ApplyNickname(cached);
                }

                Items.Add(item);
            }

            await FillMissingNicknamesAsync(generation).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            if (generation == _loadGeneration)
            {
                ErrorMessage = ex.Message;
                Items.Clear();
            }
        }
        finally
        {
            if (generation == _loadGeneration)
            {
                IsLoading = false;
            }
        }
    }

    private async Task FillMissingNicknamesAsync(int generation)
    {
        var pending = Items
            .Where(item => !string.IsNullOrWhiteSpace(item.UserName) && !item.HasDistinctNickname)
            .GroupBy(item => item.UserName, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.Key)
            .ToList();
        if (pending.Count == 0)
        {
            return;
        }

        using var gate = new SemaphoreSlim(4);
        var tasks = pending.Select(async userName =>
        {
            await gate.WaitAsync().ConfigureAwait(true);
            try
            {
                if (generation != _loadGeneration)
                {
                    return;
                }

                var profile = await _userService.GetPublicUserAsync(userName).ConfigureAwait(true);
                var nickname = profile?.UserNickname?.Trim();
                if (string.IsNullOrWhiteSpace(nickname) ||
                    string.Equals(nickname, userName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                _nicknameByUserName[userName] = nickname;
                if (generation != _loadGeneration)
                {
                    return;
                }

                foreach (var item in Items.Where(row =>
                             string.Equals(row.UserName, userName, StringComparison.OrdinalIgnoreCase)))
                {
                    item.ApplyNickname(nickname);
                }
            }
            catch
            {
                // 单个资料失败时继续显示用户名。
            }
            finally
            {
                gate.Release();
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(true);
    }

    private void NotifyPaging()
    {
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(PageText));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
    }
}
