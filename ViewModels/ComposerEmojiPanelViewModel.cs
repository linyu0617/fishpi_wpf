using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Emotion;
using FishPi.Desktop.Services.Emotion;

namespace FishPi.Desktop.ViewModels;

public partial class ComposerEmojiPanelViewModel : ObservableObject
{
    private const string FrequentCategoryKey = "__frequent__";
    private const string AllCatalogCategoryKey = "__catalog_all__";

    private readonly IFishPiEmotionService _emotionService;
    private string? _loadedAccountKey;
    private string? _selectedCategoryKey = FrequentCategoryKey;
    private ComposerEmojiCategoryKind _selectedKind = ComposerEmojiCategoryKind.Frequent;
    private IReadOnlyList<string> _catalogAllAliases = Array.Empty<string>();
    private int _groupPage;
    private int _groupPageCount;
    private int _itemPage;
    private int _itemPageCount;

    public ComposerEmojiPanelViewModel(IFishPiEmotionService emotionService) => _emotionService = emotionService;

    public ObservableCollection<ComposerEmojiCategoryViewModel> Categories { get; } = new();

    public ObservableCollection<ComposerEmojiPickItemViewModel> Items { get; } = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    [ObservableProperty]
    private string _selectionTitle = "常用表情";

    [ObservableProperty]
    private bool _canLoadMoreItems;

    public event Action<string>? InsertMarkdownRequested;

    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(HasError));

    public void ResetForAccountChange()
    {
        _loadedAccountKey = null;
        _catalogAllAliases = Array.Empty<string>();
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsLoading)
        {
            return;
        }

        if (_loadedAccountKey is not null)
        {
            await LoadSelectionAsync(refreshOnly: true).ConfigureAwait(true);
            _ = LoadMoreGroupsAsync(background: true);
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            Categories.Clear();
            Items.Clear();
            Categories.Add(new ComposerEmojiCategoryViewModel(FrequentCategoryKey, "常用", ComposerEmojiCategoryKind.Frequent));

            _selectedCategoryKey = FrequentCategoryKey;
            _selectedKind = ComposerEmojiCategoryKind.Frequent;
            SelectionTitle = "常用表情";

            var catalogTask = LoadCatalogCategoriesAsync();
            _groupPage = 0;
            _groupPageCount = 0;
            var groupsTask = LoadMoreGroupsAsync(background: true);

            await catalogTask.ConfigureAwait(true);
            await LoadSelectionAsync(refreshOnly: false).ConfigureAwait(true);

            _loadedAccountKey = "loaded";
            await groupsTask.ConfigureAwait(true);
            EnsureAllCatalogCategory();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Items.Clear();
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SelectCategoryAsync(ComposerEmojiCategoryViewModel? category)
    {
        if (category is null || IsLoading)
        {
            return;
        }

        _selectedCategoryKey = category.CategoryKey;
        _selectedKind = category.Kind;
        SelectionTitle = category.Kind switch
        {
            ComposerEmojiCategoryKind.Frequent => "常用表情",
            ComposerEmojiCategoryKind.Catalog => category.Title,
            _ => category.Title,
        };
        _itemPage = 0;
        _itemPageCount = 0;
        await LoadSelectionAsync(refreshOnly: true).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task LoadMoreGroupsAsync(bool background = false)
    {
        if (!background && IsLoading)
        {
            return;
        }

        if (_groupPage > 0 && _groupPage >= _groupPageCount)
        {
            return;
        }

        var nextPage = _groupPage + 1;

        try
        {
            var page = await _emotionService.GetEmojiGroupsAsync(nextPage).ConfigureAwait(true);
            _groupPage = page.Page;
            _groupPageCount = page.PageCount;

            var sorted = page.List
                .OrderByDescending(static group => group.Type == 1)
                .ThenBy(static group => group.Sort)
                .ToList();

            foreach (var group in sorted)
            {
                if (string.IsNullOrWhiteSpace(group.Id))
                {
                    continue;
                }

                var title = string.IsNullOrWhiteSpace(group.Name) ? "分组" : group.Name.Trim();
                if (IsAllCatalogGroupName(title))
                {
                    if (!Categories.Any(c => c.Kind == ComposerEmojiCategoryKind.Catalog))
                    {
                        Categories.Add(new ComposerEmojiCategoryViewModel(
                            AllCatalogCategoryKey,
                            title,
                            ComposerEmojiCategoryKind.Catalog));
                    }

                    continue;
                }

                if (Categories.Any(c => c.CategoryKey == group.Id))
                {
                    continue;
                }

                Categories.Add(new ComposerEmojiCategoryViewModel(group.Id, title, ComposerEmojiCategoryKind.Image));
            }
        }
        catch
        {
            // 分组列表失败不阻断常用/目录。
        }
    }

    [RelayCommand]
    private async Task LoadMoreItemsAsync()
    {
        if (IsLoading || !CanLoadMoreItems || _selectedKind != ComposerEmojiCategoryKind.Image)
        {
            return;
        }

        await LoadGroupItemsPageAsync(append: true).ConfigureAwait(true);
    }

    [RelayCommand]
    private void Pick(ComposerEmojiPickItemViewModel? item)
    {
        if (item is null || string.IsNullOrWhiteSpace(item.InsertMarkdown))
        {
            return;
        }

        InsertMarkdownRequested?.Invoke(item.InsertMarkdown);
    }

    [RelayCommand]
    private async Task RetryAsync()
    {
        if (_loadedAccountKey is null && Categories.Count <= 1)
        {
            await LoadAsync().ConfigureAwait(true);
            return;
        }

        await LoadSelectionAsync(refreshOnly: true).ConfigureAwait(true);
    }

    private async Task LoadCatalogCategoriesAsync()
    {
        try
        {
            var options = await _emotionService.GetEmotionOptionsAsync().ConfigureAwait(true);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var all = new List<string>();
            foreach (var group in options.Groups)
            {
                foreach (var alias in group)
                {
                    if (string.IsNullOrWhiteSpace(alias))
                    {
                        continue;
                    }

                    var trimmed = alias.Trim();
                    if (seen.Add(trimmed))
                    {
                        all.Add(trimmed);
                    }
                }
            }

            _catalogAllAliases = all;
        }
        catch
        {
            _catalogAllAliases = Array.Empty<string>();
        }
    }

    private void EnsureAllCatalogCategory()
    {
        if (_catalogAllAliases.Count == 0)
        {
            return;
        }

        if (Categories.Any(c => c.Kind == ComposerEmojiCategoryKind.Catalog))
        {
            return;
        }

        var insertAt = Categories.Count > 0 ? 1 : 0;
        Categories.Insert(insertAt, new ComposerEmojiCategoryViewModel(
            AllCatalogCategoryKey,
            "全部",
            ComposerEmojiCategoryKind.Catalog));
    }

    private static bool IsAllCatalogGroupName(string title) =>
        string.Equals(title.Trim(), "全部", StringComparison.Ordinal);

    private async Task LoadSelectionAsync(bool refreshOnly = false)
    {
        if (!refreshOnly)
        {
            IsLoading = true;
        }

        ErrorMessage = null;
        Items.Clear();
        CanLoadMoreItems = false;

        try
        {
            switch (_selectedKind)
            {
                case ComposerEmojiCategoryKind.Frequent:
                {
                    var aliases = await _emotionService.GetFrequentAliasesAsync().ConfigureAwait(true);
                    foreach (var alias in aliases)
                    {
                        if (string.IsNullOrWhiteSpace(alias))
                        {
                            continue;
                        }

                        Items.Add(CreateAliasItem(alias.Trim()));
                    }

                    break;
                }

                case ComposerEmojiCategoryKind.Catalog:
                {
                    if (!string.Equals(_selectedCategoryKey, AllCatalogCategoryKey, StringComparison.Ordinal))
                    {
                        break;
                    }

                    foreach (var alias in _catalogAllAliases)
                    {
                        Items.Add(CreateAliasItem(alias));
                    }

                    break;
                }

                case ComposerEmojiCategoryKind.Image:
                {
                    _itemPage = 0;
                    _itemPageCount = 0;
                    await LoadGroupItemsPageAsync(append: false).ConfigureAwait(true);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            if (!refreshOnly)
            {
                IsLoading = false;
            }
        }
    }

    private async Task LoadGroupItemsPageAsync(bool append)
    {
        if (_selectedKind != ComposerEmojiCategoryKind.Image || string.IsNullOrWhiteSpace(_selectedCategoryKey))
        {
            return;
        }

        if (!append)
        {
            _itemPage = 0;
            _itemPageCount = 0;
            Items.Clear();
        }

        if (_itemPage > 0 && _itemPage >= _itemPageCount)
        {
            CanLoadMoreItems = false;
            return;
        }

        var nextPage = _itemPage + 1;
        var page = await _emotionService.GetGroupEmojisAsync(_selectedCategoryKey, nextPage).ConfigureAwait(true);
        _itemPage = page.Page;
        _itemPageCount = page.PageCount;
        CanLoadMoreItems = page.HasMore;

        foreach (var dto in page.List)
        {
            var item = CreateImageItem(dto);
            if (item is not null)
            {
                Items.Add(item);
            }
        }
    }

    private static ComposerEmojiPickItemViewModel CreateAliasItem(string alias)
    {
        var insert = EmojiMarkdown.FormatAlias(alias);
        string? previewText = null;
        string? imageUrl = null;
        var isImage = false;

        if (EmojiAliasResolver.TryResolve(alias, out var url, out var glyph))
        {
            if (!string.IsNullOrWhiteSpace(url))
            {
                imageUrl = url;
                isImage = true;
            }
            else
            {
                previewText = glyph;
            }
        }

        return new ComposerEmojiPickItemViewModel(alias, insert, previewText, imageUrl, isImage);
    }

    private static ComposerEmojiPickItemViewModel? CreateImageItem(EmojiItemDto dto)
    {
        var name = string.IsNullOrWhiteSpace(dto.Name) ? "表情" : dto.Name.Trim();
        var url = string.IsNullOrWhiteSpace(dto.Url) ? null : dto.Url.Trim();
        if (url is null && string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var insert = EmojiMarkdown.Format(name, url);
        return new ComposerEmojiPickItemViewModel(name, insert, previewText: null, url, isImage: url is not null);
    }
}