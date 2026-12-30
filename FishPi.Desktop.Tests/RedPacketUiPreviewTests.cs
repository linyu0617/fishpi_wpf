using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Models.User;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.User;
using FishPi.Desktop.ViewModels;
using FishPi.Desktop.Views.Controls;
using FishPi.Desktop.Views.Dialogs;

namespace FishPi.Desktop.Tests;

public sealed class RedPacketUiPreviewTests
{
    [Fact]
    public void RpsWinDetail_ShowsBattleAndPointDeltas()
    {
        RunSta(() =>
        {
            var window = new OpenRedPacketWindow(owner: null, new DetailStub(CreateRpsWinDetail()), "rps-1");
            PlaceOffScreen(window);
            ShowAndWaitForDetail(window);
            Assert.Equal(Visibility.Visible, ((FrameworkElement)window.FindName("RpsBattlePanel")).Visibility);
            Assert.Equal(Visibility.Collapsed, ((FrameworkElement)window.FindName("ResultPanel")).Visibility);
            Assert.Equal("你赢了", ((TextBlock)window.FindName("RpsOutcomeText")).Text);
            SavePreview(window, "rps-win-detail.png");
            window.Close();
        });
    }

    [Fact]
    public void RpsClaimSeed_ShowsWinWhenDetailHasNoClaimYet()
    {
        RunSta(() =>
        {
            var incomplete = new RedPacketDetailData
            {
                Id = "rps-seed",
                Type = RedPacketRules.TypeRockPaperScissors,
                Message = "来猜拳",
                Count = 1,
                Got = 0,
                PoolPoints = 217,
                Sender = new RedPacketUserDto { UserName = "alin", UserNickname = "阿林" },
            };
            var window = new OpenRedPacketWindow(
                owner: null,
                new DetailStub(incomplete),
                "rps-seed",
                claimSeed: new RedPacketClaimResultData
                {
                    Id = "rps-seed",
                    Amount = 217,
                    Gesture = RedPacketRules.GesturePaper,
                    Outcome = "win",
                    SenderRefundPoints = 0,
                });
            PlaceOffScreen(window);
            ShowAndWaitForDetail(window);
            Assert.Equal("你赢了", ((TextBlock)window.FindName("RpsOutcomeText")).Text);
            Assert.Equal("+217", ((TextBlock)window.FindName("ClaimerDeltaText")).Text);
            SavePreview(window, "rps-claim-seed.png");
            window.Close();
        });
    }

    [Fact]
    public void OrdinaryClaimedDetail_HasNoOpenSeal()
    {
        RunSta(() =>
        {
            var window = new OpenRedPacketWindow(owner: null, new DetailStub(CreateOrdinaryClaimedDetail()), "rp-1");
            PlaceOffScreen(window);
            ShowAndWaitForDetail(window);
            Assert.Equal(Visibility.Visible, ((FrameworkElement)window.FindName("ResultPanel")).Visibility);
            Assert.Equal(Visibility.Collapsed, ((FrameworkElement)window.FindName("RpsBattlePanel")).Visibility);
            Assert.Equal("+32", ((TextBlock)window.FindName("AmountText")).Text);
            Assert.Null(window.FindName("OpenButton"));
            SavePreview(window, "ordinary-claimed-detail.png");
            window.Close();
        });
    }

    [Fact]
    public void SendWindow_HeartbeatHasNoRiskCheckbox()
    {
        RunSta(() =>
        {
            var window = new SendRedPacketWindow(
                owner: null,
                new StubChatService(),
                new StubUserService(),
                currentUserId: "1",
                currentUserName: "tester");
            PlaceOffScreen(window);
            window.Show();
            window.UpdateLayout();
            var heartbeat = Assert.IsType<Button>(window.FindName("HeartbeatTab"));
            heartbeat.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            Assert.Null(window.FindName("HeartbeatRiskCheck"));
            Assert.Null(window.FindName("HeartbeatRiskPanel"));
            SavePreview(window, "send-heartbeat.png");
            window.Close();
        });
    }

    [Fact]
    public void SendWindow_RockPaperScissorsShowsGestureIcons()
    {
        RunSta(() =>
        {
            var window = new SendRedPacketWindow(
                owner: null,
                new StubChatService(),
                new StubUserService(),
                currentUserId: "1",
                currentUserName: "tester");
            PlaceOffScreen(window);
            window.Show();
            window.UpdateLayout();
            var rps = Assert.IsType<Button>(window.FindName("RockPaperScissorsTab"));
            rps.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            Assert.Equal(Visibility.Visible, Assert.IsType<StackPanel>(window.FindName("GesturePanel")).Visibility);
            SavePreview(window, "send-rps.png");
            window.Close();
        });
    }

    [Fact]
    public void RpsCard_ShowsColoredGestureButtons()
    {
        RunSta(() =>
        {
            var item = new ChatMessageItemViewModel(
                messageId: "rps-card",
                createdAt: DateTimeOffset.Now,
                authorName: "阿林",
                authorAccountKey: "alin",
                authorLoginName: "alin",
                isOutgoing: false,
                kind: ChatMessageDisplayKind.RedPacket,
                previewText: "猜拳",
                redPacket: new RedPacketCardSnapshot
                {
                    Type = RedPacketRules.TypeRockPaperScissors,
                    Message = "来猜拳",
                    Money = 256,
                    Count = 1,
                    Got = 0,
                });
            var bubble = new ChatMessageBubble { DataContext = item };
            var host = new Window
            {
                Width = 460,
                Height = 220,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = new SolidColorBrush(Color.FromRgb(0x2A, 0x2B, 0x31)),
                Content = bubble,
                ShowInTaskbar = false,
            };
            PlaceOffScreen(host);
            host.Show();
            host.UpdateLayout();
            Assert.True(item.ShowRockPaperScissorsGestures);
            Assert.Equal("本局 256 积分", item.RedPacketStakeText);
            SavePreview(host, "rps-card.png");
            host.Close();
        });
    }

    private static RedPacketDetailData CreateRpsWinDetail() => new()
    {
        Id = "rps-1",
        Type = RedPacketRules.TypeRockPaperScissors,
        Message = "来猜拳",
        Count = 1,
        Got = 1,
        PoolPoints = 217,
        SenderGesture = RedPacketRules.GestureRock,
        Sender = new RedPacketUserDto { UserName = "alin", UserNickname = "阿林" },
        CurrentUserClaim = new RedPacketCurrentUserClaimDto
        {
            Amount = 217,
            Gesture = RedPacketRules.GesturePaper,
            Outcome = "win",
            SenderRefundPoints = 0,
        },
        Claims =
        [
            new RedPacketClaimDto
            {
                Amount = 217,
                Gesture = RedPacketRules.GesturePaper,
                Outcome = "win",
                SenderRefundPoints = 0,
                User = new RedPacketUserDto { UserName = "xiaoyu", UserNickname = "小鱼" },
            },
        ],
    };

    private static RedPacketDetailData CreateOrdinaryClaimedDetail() => new()
    {
        Id = "rp-1",
        Type = RedPacketRules.TypeRandom,
        Message = "恭喜发财，大吉大利",
        Count = 3,
        Got = 1,
        Sender = new RedPacketUserDto { UserName = "alin", UserNickname = "阿林" },
        CurrentUserClaim = new RedPacketCurrentUserClaimDto { Amount = 32 },
        Claims =
        [
            new RedPacketClaimDto
            {
                Amount = 32,
                User = new RedPacketUserDto { UserName = "xiaoyu", UserNickname = "小鱼" },
            },
        ],
    };

    private static void PlaceOffScreen(Window window)
    {
        window.ShowInTaskbar = false;
        window.ShowActivated = false;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -20000;
        window.Top = -20000;
    }

    private static void ShowAndWaitForDetail(OpenRedPacketWindow window)
    {
        window.Show();
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < deadline)
        {
            window.Dispatcher.Invoke(() => { }, DispatcherPriority.Background);
            if (window.FindName("EnvelopeBorder") is FrameworkElement envelope &&
                envelope.Visibility == Visibility.Visible)
            {
                window.UpdateLayout();
                return;
            }

            Thread.Sleep(20);
        }

        throw new TimeoutException("红包详情没有在时限内加载完成。");
    }

    private static void SavePreview(Window window, string fileName)
    {
        window.UpdateLayout();
        var width = Math.Max(1, (int)Math.Ceiling(window.ActualWidth));
        var height = Math.Max(1, (int)Math.Ceiling(window.ActualHeight));
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        var directory = Path.Combine(Path.GetTempPath(), "fishpi-ui-preview");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    private static void RunSta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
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

    private sealed class DetailStub : IFishPiRedPacketService
    {
        private readonly RedPacketDetailData _detail;

        public DetailStub(RedPacketDetailData detail) => _detail = detail;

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
            Task.FromResult(RedPacketOperationResult<RedPacketDetailData>.Ok(_detail));

        public Task<RedPacketOperationResult<RedPacketClaimResultData>> ClaimAsync(
            string packetId,
            bool riskAccepted,
            string idempotencyKey,
            int? gesture = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(RedPacketOperationResult<RedPacketClaimResultData>.Fail("stub"));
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
}
