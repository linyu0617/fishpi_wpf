using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.User;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.User;
using FishPi.Desktop.Views.Dialogs;

namespace FishPi.Desktop.Tests;

public sealed class SendRedPacketWindowTests
{
    [Fact]
    public void Constructor_DoesNotThrowDuringXamlLoad()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var window = new SendRedPacketWindow(
                    owner: null,
                    new StubChatService(),
                    new StubUserService(),
                    currentUserId: "1",
                    currentUserName: "tester");
                window.Close();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
    }

    [Fact]
    public void OpenWindow_Constructor_AppliesSkinWithoutThrowing()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var window = new OpenRedPacketWindow(owner: null, new StubRedPacketService(), "1");
                window.Close();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
    }

    private sealed class StubChatService : IFishPiChatService
    {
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
            Task.FromResult<IReadOnlyList<ChatUserBriefDto>>(Array.Empty<ChatUserBriefDto>());

        public Task<ChatTopicUpdateResult> UpdateTopicAsync(
            string topicText,
            string idempotencyKey,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(ChatTopicUpdateResult.Ok(topicText, 16));
    }

    private sealed class StubUserService : IFishPiUserService
    {
        public Task<UserProfileCard> LoadProfileCardAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserProfileCard());

        public Task<UserProfileCard> LoadPublicProfileCardAsync(string userName, CancellationToken cancellationToken = default) =>
            Task.FromResult(new UserProfileCard());

        public Task<PublicUserData?> GetPublicUserAsync(string userName, CancellationToken cancellationToken = default) =>
            Task.FromResult<PublicUserData?>(null);
    }

    private sealed class StubRedPacketService : IFishPiRedPacketService
    {
        public Task<RedPacketTypesData?> GetTypesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<RedPacketTypesData?>(null);

        public Task<RedPacketOperationResult<RedPacketCreateData>> CreateAsync(
            RedPacketCreateRequest request,
            string idempotencyKey,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(RedPacketOperationResult<RedPacketCreateData>.Fail("stub"));

        public Task<RedPacketOperationResult<RedPacketDetailData>> GetDetailAsync(
            string packetId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(RedPacketOperationResult<RedPacketDetailData>.Fail("stub"));

        public Task<RedPacketOperationResult<RedPacketClaimResultData>> ClaimAsync(
            string packetId,
            bool riskAccepted,
            string idempotencyKey,
            int? gesture = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(RedPacketOperationResult<RedPacketClaimResultData>.Fail("stub"));
    }
}
