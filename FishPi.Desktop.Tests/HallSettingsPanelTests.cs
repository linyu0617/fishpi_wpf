using System.Text.Json;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.User;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.User;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Tests;

public sealed class HallSettingsPanelTests
{
    [Fact]
    public async Task Load_ShowsPreviewMembersAndOnlineCount()
    {
        var panel = CreatePanel(CreateUsers(16));
        panel.ApplyRoomHeader("码农组", "今晚摸鱼", 16);

        await panel.LoadAsync();

        Assert.Equal("码农组", panel.RoomName);
        Assert.Equal("今晚摸鱼", panel.TopicText);
        Assert.Equal(16, panel.OnlineCount);
        Assert.Equal(14, panel.VisibleMembers.Count);
        Assert.True(panel.CanShowAllMembers);
    }

    [Fact]
    public async Task Search_FiltersByNicknameOrUserName()
    {
        var panel = CreatePanel(
        [
            new ChatUserBriefDto { UserName = "alice", UserNickname = "爱丽丝" },
            new ChatUserBriefDto { UserName = "bob", UserNickname = "鲍勃" },
        ]);

        await panel.LoadAsync();
        panel.MemberSearchText = " Alice ";

        var member = Assert.Single(panel.VisibleMembers);
        Assert.Equal("alice", member.UserName);
        Assert.Equal("爱丽丝(alice)", member.ListLabel);
        Assert.False(panel.CanShowAllMembers);
    }

    [Fact]
    public async Task Load_FillsNicknameFromPublicProfileWhenOnlineListHasOnlyUserName()
    {
        var panel = CreatePanel(
            [new ChatUserBriefDto { UserName = "alice" }],
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["alice"] = "爱丽丝",
            });

        await panel.LoadAsync();

        var member = Assert.Single(panel.VisibleMembers);
        Assert.Equal("爱丽丝", member.DisplayName);
        Assert.Equal("爱丽丝(alice)", member.ListLabel);
        Assert.Equal("爱丽", member.AvatarInitial);
    }

    [Fact]
    public async Task Load_UsesChatNicknameHintBeforeProfileLookup()
    {
        var panel = CreatePanel([new ChatUserBriefDto { UserName = "alice" }]);
        panel.ApplyChatNicknameHints(
        [
            new ChatMessageItemViewModel(
                messageId: "1",
                createdAt: DateTimeOffset.UtcNow,
                authorName: "爱丽丝",
                authorAccountKey: "alice",
                authorLoginName: "alice",
                isOutgoing: false,
                kind: ChatMessageDisplayKind.Text,
                previewText: "hi"),
        ]);

        await panel.LoadAsync();

        var member = Assert.Single(panel.VisibleMembers);
        Assert.Equal("爱丽丝(alice)", member.ListLabel);
    }

    [Fact]
    public void OnlineUserJson_ReadsNicknameFromNestedUserAndAliases()
    {
        const string json = """
            {
              "list": [
                { "userName": "alice", "user": { "userNickname": "爱丽丝" } },
                { "username": "bob", "nickname": "鲍勃" }
              ]
            }
            """;

        var data = JsonSerializer.Deserialize<ChatOnlineUsersData>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(data);
        Assert.Equal(2, data!.EffectiveUsers.Count);
        Assert.Equal("爱丽丝", data.EffectiveUsers[0].EffectiveNickname);
        Assert.Equal("bob", data.EffectiveUsers[1].UserName);
        Assert.Equal("鲍勃", data.EffectiveUsers[1].EffectiveNickname);
    }

    private static HallSettingsPanelViewModel CreatePanel(
        IReadOnlyList<ChatUserBriefDto> users,
        IReadOnlyDictionary<string, string>? nicknames = null) =>
        new(new StubChatService(users), new StubUserService(nicknames));

    private static List<ChatUserBriefDto> CreateUsers(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new ChatUserBriefDto
            {
                UserName = $"user{i}",
                UserNickname = $"成员{i}",
            })
            .ToList();

    private sealed class StubChatService : IFishPiChatService
    {
        private readonly IReadOnlyList<ChatUserBriefDto> _users;

        public StubChatService(IReadOnlyList<ChatUserBriefDto> users) => _users = users;

        public Task<ChatRoomSnapshot> LoadRoomSnapshotAsync(int messageSize = 30, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatRoomSnapshot());

        public Task<ChatMessagesFetchResult> GetMessagesAsync(
            int size = 50,
            string? afterMessageId = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatMessagesFetchResult());

        public Task<ChatSendResult> SendMessageAsync(
            string content,
            string idempotencyKey,
            CancellationToken cancellationToken = default,
            string? replyToMessageId = null) =>
            Task.FromResult(ChatSendResult.Fail("stub"));

        public Task<IReadOnlyList<ChatUserBriefDto>> GetOnlineUsersAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_users);

        public Task<ChatTopicUpdateResult> UpdateTopicAsync(
            string topicText,
            string idempotencyKey,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(ChatTopicUpdateResult.Ok(topicText, 16));
    }

    private sealed class StubUserService : IFishPiUserService
    {
        private readonly IReadOnlyDictionary<string, string> _nicknames;

        public StubUserService(IReadOnlyDictionary<string, string>? nicknames) =>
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
