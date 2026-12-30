using System.Text.Json;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Breezemoon;
using FishPi.Desktop.Models.User;
using FishPi.Desktop.Services.Breezemoon;
using FishPi.Desktop.Services.User;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Tests;

public sealed class BreezemoonPanelTests
{
    [Fact]
    public async Task Load_ShowsFirstPageOfTen()
    {
        var service = new StubBreezemoonService(CreateItems(25));
        var panel = new BreezemoonPanelViewModel(service, new StubUserService());

        await panel.LoadAsync();

        Assert.Equal(1, panel.Page);
        Assert.Equal(10, panel.Items.Count);
        Assert.True(panel.CanGoNext);
        Assert.False(panel.CanGoPrevious);
        Assert.Equal(10, service.LastSize);
    }

    [Fact]
    public async Task NextPage_LoadsFollowingTen()
    {
        var panel = new BreezemoonPanelViewModel(new StubBreezemoonService(CreateItems(25)), new StubUserService());
        await panel.LoadAsync();

        await panel.NextPageCommand.ExecuteAsync(null);

        Assert.Equal(2, panel.Page);
        Assert.Equal("bm-11", panel.Items[0].Id);
        Assert.True(panel.CanGoPrevious);
    }

    [Fact]
    public async Task Publish_ClearsDraftAndReloadsFirstPage()
    {
        var service = new StubBreezemoonService(CreateItems(3));
        var panel = new BreezemoonPanelViewModel(service, new StubUserService())
        {
            DraftContent = "今晚月色真美",
        };

        await panel.PublishAsync();

        Assert.Equal("今晚月色真美", service.LastPublished);
        Assert.Equal(string.Empty, panel.DraftContent);
        Assert.Equal("已发布", panel.StatusMessage);
        Assert.Equal(1, panel.Page);
    }

    [Fact]
    public async Task Load_FillsNicknameFromPublicProfile()
    {
        var panel = new BreezemoonPanelViewModel(
            new StubBreezemoonService(
            [
                new BreezemoonDto
                {
                    OId = "1",
                    AuthorName = "alice",
                    Content = "hello",
                },
            ]),
            new StubUserService(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["alice"] = "爱丽丝",
            }));

        await panel.LoadAsync();

        var item = Assert.Single(panel.Items);
        Assert.Equal("爱丽丝(alice)", item.AuthorLabel);
    }

    [Fact]
    public void QuoteMarkdown_UsesMemberBreezemoonUrl()
    {
        var markdown = BreezemoonPresentation.BuildQuoteMarkdown(new BreezemoonDto
        {
            OId = "abc",
            AuthorName = "alice",
        });

        Assert.Equal("[清风明月](https://fishpi.cn/member/alice/breezemoons/abc)", markdown);
    }

    [Fact]
    public void ListJson_ReadsV3ListAndLegacyFields()
    {
        const string json = """
            {
              "list": [
                {
                  "oId": "9",
                  "breezemoonAuthorName": "bob",
                  "userNickname": "鲍勃",
                  "breezemoonContent": "<p>清风</p>",
                  "timeAgo": "1分钟前"
                }
              ],
              "pagination": { "p": 1, "size": 10, "pageCount": 3 }
            }
            """;

        var data = JsonSerializer.Deserialize<BreezemoonListData>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(data);
        var dto = Assert.Single(data!.EffectiveList);
        Assert.Equal("9", dto.EffectiveId);
        Assert.Equal("bob", dto.EffectiveUserName);
        Assert.Equal("鲍勃", dto.EffectiveNickname);
        Assert.Equal("清风", BreezemoonPresentation.ToPlainText(dto.EffectiveContent));
        Assert.Equal(3, data.Pagination?.EffectivePageCount);
    }

    [Fact]
    public void ListJson_ReadsV3AuthorAndUnixCreatedAt()
    {
        const string json = """
            {
              "list": [
                {
                  "id": "1770000000000",
                  "content": "今日晴",
                  "contentHtml": "<p>今日晴</p>",
                  "createdAt": 1770000000000,
                  "author": { "userName": "alice", "userNickname": "爱丽丝" }
                }
              ],
              "pagination": { "p": 1, "size": 10, "pageCount": 1 }
            }
            """;

        var data = JsonSerializer.Deserialize<BreezemoonListData>(
            json,
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters = { new FishPi.Desktop.Helpers.FlexibleUnixMsJsonConverter() },
            });
        var dto = Assert.Single(data!.EffectiveList);
        Assert.Equal("1770000000000", dto.EffectiveId);
        Assert.Equal("alice", dto.EffectiveUserName);
        Assert.Equal("爱丽丝", dto.EffectiveNickname);
        Assert.Equal("今日晴", dto.EffectiveContent);
        Assert.False(string.IsNullOrWhiteSpace(dto.EffectiveTimeText));
    }

    private static List<BreezemoonDto> CreateItems(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new BreezemoonDto
            {
                OId = $"bm-{i}",
                AuthorName = $"user{i}",
                UserNickname = $"成员{i}",
                Content = $"内容{i}",
                TimeAgo = "刚刚",
            })
            .ToList();

    private sealed class StubBreezemoonService : IFishPiBreezemoonService
    {
        private readonly IReadOnlyList<BreezemoonDto> _items;

        public StubBreezemoonService(IReadOnlyList<BreezemoonDto> items) => _items = items;

        public int LastSize { get; private set; }

        public string? LastPublished { get; private set; }

        public Task<BreezemoonListResult> GetListAsync(
            int page = 1,
            int size = 10,
            CancellationToken cancellationToken = default)
        {
            LastSize = size;
            var safePage = Math.Max(page, 1);
            var slice = _items.Skip((safePage - 1) * size).Take(size).ToList();
            var pageCount = Math.Max(1, (int)Math.Ceiling(_items.Count / (double)size));
            return Task.FromResult(BreezemoonListResult.Ok(slice, safePage, pageCount, safePage < pageCount));
        }

        public Task<BreezemoonPublishResult> PublishAsync(
            string content,
            string idempotencyKey,
            CancellationToken cancellationToken = default)
        {
            LastPublished = content;
            return Task.FromResult(BreezemoonPublishResult.Ok());
        }
    }

    private sealed class StubUserService : IFishPiUserService
    {
        private readonly IReadOnlyDictionary<string, string> _nicknames;

        public StubUserService(IReadOnlyDictionary<string, string>? nicknames = null) =>
            _nicknames = nicknames ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Task<UserProfileCard> LoadProfileCardAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserProfileCard());

        public Task<UserProfileCard> LoadPublicProfileCardAsync(string userName, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserProfileCard());

        public Task<PublicUserData?> GetPublicUserAsync(string userName, CancellationToken cancellationToken = default)
        {
            if (_nicknames.TryGetValue(userName, out var nickname))
            {
                return Task.FromResult<PublicUserData?>(new PublicUserData
                {
                    UserName = userName,
                    UserNickname = nickname,
                });
            }

            return Task.FromResult<PublicUserData?>(null);
        }
    }
}
