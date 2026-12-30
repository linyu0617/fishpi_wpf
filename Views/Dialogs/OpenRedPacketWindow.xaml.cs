using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Services.Chat;

namespace FishPi.Desktop.Views.Dialogs;

public partial class OpenRedPacketWindow : Window
{
    private readonly IFishPiRedPacketService _redPacketService;
    private readonly string _packetId;
    private readonly ObservableCollection<ClaimRow> _claims = new();
    private readonly bool _isOwnPacket;
    private readonly RedPacketClaimResultData? _claimSeed;
    private RedPacketDetailData? _detail;

    public OpenRedPacketWindow(
        Window? owner,
        IFishPiRedPacketService redPacketService,
        string packetId,
        bool isOwnPacket = false,
        RedPacketClaimResultData? claimSeed = null)
    {
        Owner = owner;
        _redPacketService = redPacketService;
        _packetId = packetId;
        _isOwnPacket = isOwnPacket;
        _claimSeed = claimSeed;
        InitializeComponent();
        ClaimsList.ItemsSource = _claims;
        ResultPanel.Visibility = Visibility.Collapsed;
        RpsBattlePanel.Visibility = Visibility.Collapsed;
        EnvelopeBorder.Visibility = Visibility.Collapsed;
        LoadingBorder.Visibility = Visibility.Visible;
        LoadingText.Text = "正在读取红包…";
        Loaded += async (_, _) => await LoadDetailAsync().ConfigureAwait(true);
    }

    public RedPacketDetailData? LatestDetail => _detail;

    private async Task LoadDetailAsync()
    {
        LoadingText.Text = "正在读取红包…";
        var result = await _redPacketService.GetDetailAsync(_packetId).ConfigureAwait(true);
        if (!result.IsSuccess || result.Data is null)
        {
            if (_claimSeed is not null)
            {
                ApplyDetail(CreateDetailFromClaimSeed(_claimSeed));
                return;
            }

            LoadingText.Text = result.ErrorMessage ?? "读取红包失败。";
            return;
        }

        ApplyDetail(MergeClaimSeed(result.Data, _claimSeed));
    }

    private void ApplyDetail(RedPacketDetailData detail)
    {
        _detail = detail;
        var claimedOrFinished = detail.CurrentUserClaim is not null
                                || (detail.Count > 0 && detail.Got >= detail.Count);
        ApplySkin(RedPacketSkin.For(detail.Type), claimedOrFinished);
        var sender = ResolveDisplayName(detail.Sender) ?? "摸鱼派";
        SenderText.Text = $"{sender} 的红包";
        TypeText.Text = RedPacketRules.DisplayName(detail.Type);
        if (string.Equals(detail.Type, RedPacketRules.TypeRockPaperScissors, StringComparison.OrdinalIgnoreCase))
        {
            var stakeText = RedPacketRules.FormatRockPaperScissorsStake(detail.PoolPoints, detail.Money);
            if (!string.IsNullOrWhiteSpace(stakeText))
            {
                TypeText.Text = $"{TypeText.Text} · {stakeText}";
            }
        }
        BlessingText.Text = string.IsNullOrWhiteSpace(detail.Message)
            ? RedPacketRules.DefaultMessage
            : detail.Message.Trim();
        ProgressText.Text = detail.Count > 0
            ? $"已领取 {detail.Got}/{detail.Count}"
            : "领取详情";

        var rps = string.Equals(detail.Type, RedPacketRules.TypeRockPaperScissors, StringComparison.OrdinalIgnoreCase);
        _claims.Clear();
        foreach (var claim in detail.Claims ?? [])
        {
            _claims.Add(CreateClaimRow(claim, rps));
        }

        ResultPanel.Visibility = Visibility.Collapsed;
        RpsBattlePanel.Visibility = Visibility.Collapsed;

        if (rps)
        {
            ApplyRockPaperScissorsDetail(detail);
        }
        else if (detail.CurrentUserClaim is not null)
        {
            ShowAmount(detail.CurrentUserClaim.Amount);
            StatusText.Text = "红包已领取";
        }
        else if (detail.Legacy)
        {
            StatusText.Text = "旧版红包仅可查看领取记录。";
        }
        else if (detail.Count > 0 && detail.Got >= detail.Count)
        {
            StatusText.Text = "手慢了，红包已被领完。";
        }
        else
        {
            StatusText.Text = "领取详情";
        }

        LoadingBorder.Visibility = Visibility.Collapsed;
        EnvelopeBorder.Visibility = Visibility.Visible;
        FitToContent();
    }

    private void ApplyRockPaperScissorsDetail(RedPacketDetailData detail)
    {
        RpsBattlePanel.Visibility = Visibility.Visible;
        var claim = detail.Claims?.FirstOrDefault();
        var senderGesture = detail.SenderGesture ?? detail.Gesture;
        var claimerGesture = detail.CurrentUserClaim?.Gesture ?? claim?.Gesture ?? _claimSeed?.Gesture;
        var outcome = detail.CurrentUserClaim?.Outcome ?? claim?.Outcome ?? _claimSeed?.Outcome;
        var rawClaimerAmount = detail.CurrentUserClaim?.Amount ?? claim?.Amount ?? _claimSeed?.Amount;
        var claimerAmount = rawClaimerAmount is int raw
            ? RedPacketRules.SignedClaimerAmount(raw, outcome)
            : (int?)null;
        var senderRefund = detail.CurrentUserClaim?.SenderRefundPoints ?? claim?.SenderRefundPoints ?? _claimSeed?.SenderRefundPoints;
        var viewerClaimed = detail.CurrentUserClaim is not null || _claimSeed is not null;

        SenderRoleText.Text = ResolveDisplayName(detail.Sender) ?? "发送者";
        ClaimerRoleText.Text = ResolveDisplayName(claim?.User) ?? (viewerClaimed ? "你" : "领取者");
        PaintGesture(SenderGestureIcon, SenderGestureName, senderGesture);
        PaintGesture(ClaimerGestureIcon, ClaimerGestureName, claimerGesture);

        if (claim is null && detail.CurrentUserClaim is null && _claimSeed is null)
        {
            RpsOutcomeText.Text = _isOwnPacket ? "等待对手出拳" : "点卡片右侧出拳领取";
            RpsOutcomeText.Foreground = Brushes.White;
            SenderDeltaText.Text = string.Empty;
            ClaimerDeltaText.Text = string.Empty;
            var stake = RedPacketRules.ResolveRockPaperScissorsStake(detail.PoolPoints, detail.Money);
            StatusText.Text = stake is int amount
                ? (_isOwnPacket
                    ? $"本局 {amount} 积分。发送者不能领取，可查看详情。"
                    : $"本局 {amount} 积分，输了会扣除同等积分。")
                : (_isOwnPacket
                    ? "猜拳红包发送者不能领取，可查看详情。"
                    : "尚未结算");
            return;
        }

        RpsOutcomeText.Text = RedPacketRules.OutcomeHeadline(outcome, _isOwnPacket, viewerClaimed);
        PaintOutcome(outcome, viewerClaimed);
        PaintDelta(SenderDeltaText, senderRefund ?? InferSenderDelta(detail, outcome, claimerAmount));
        PaintDelta(ClaimerDeltaText, claimerAmount ?? 0);
        StatusText.Text = string.IsNullOrWhiteSpace(outcome)
            ? "猜拳已结算"
            : $"{RedPacketRules.GestureShortName(senderGesture)} 对 {RedPacketRules.GestureShortName(claimerGesture)} · {RedPacketRules.OutcomeName(outcome)}";
    }

    private void PaintOutcome(string? outcome, bool viewerClaimed)
    {
        if (string.Equals(outcome, "tie", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(outcome))
        {
            RpsOutcomeText.Foreground = Brushes.White;
            return;
        }

        var claimerWon = string.Equals(outcome, "win", StringComparison.OrdinalIgnoreCase);
        var viewerWon = _isOwnPacket ? !claimerWon : claimerWon;
        RpsOutcomeText.Foreground = viewerWon
            ? new SolidColorBrush(Color.FromRgb(0xFF, 0xF4, 0xC8))
            : new SolidColorBrush(Color.FromRgb(0xFF, 0xC9, 0xC0));
    }

    private static void PaintDelta(System.Windows.Controls.TextBlock block, int amount)
    {
        block.Text = FormatSigned(amount);
        block.Foreground = amount > 0
            ? new SolidColorBrush(Color.FromRgb(0xFF, 0xF4, 0xC8))
            : amount < 0
                ? new SolidColorBrush(Color.FromRgb(0xFF, 0xC9, 0xC0))
                : new SolidColorBrush(Color.FromRgb(0xD6, 0xE6, 0xFF));
    }

    private static int InferSenderDelta(RedPacketDetailData detail, string? outcome, int? claimerAmount)
    {
        var pool = detail.PoolPoints ?? 0;
        if (string.Equals(outcome, "lose", StringComparison.OrdinalIgnoreCase))
        {
            return claimerAmount is int lost ? Math.Abs(lost) * 2 : pool * 2;
        }

        if (string.Equals(outcome, "tie", StringComparison.OrdinalIgnoreCase))
        {
            return pool;
        }

        return 0;
    }

    private static void PaintGesture(FishPi.Desktop.Views.Controls.RpsGestureIcon icon, System.Windows.Controls.TextBlock name, int? gesture)
    {
        icon.Gesture = gesture;
        name.Text = RedPacketRules.GestureShortName(gesture);
    }

    private static RedPacketDetailData MergeClaimSeed(RedPacketDetailData detail, RedPacketClaimResultData? seed)
    {
        if (seed is null || detail.CurrentUserClaim is not null)
        {
            return detail;
        }

        return new RedPacketDetailData
        {
            Id = detail.Id,
            Type = detail.Type,
            Message = detail.Message,
            Money = detail.Money,
            Count = detail.Count,
            Got = detail.Got > 0 ? detail.Got : 1,
            RedPacketSkinId = detail.RedPacketSkinId,
            PrincipalPoints = detail.PrincipalPoints,
            PoolPoints = detail.PoolPoints,
            TaxPoints = detail.TaxPoints,
            CreatedAt = detail.CreatedAt,
            Sender = detail.Sender,
            Claims = detail.Claims,
            CurrentUserClaim = new RedPacketCurrentUserClaimDto
            {
                Amount = seed.Amount,
                ClaimedAt = seed.ClaimedAt,
                Gesture = seed.Gesture,
                Outcome = seed.Outcome,
                SenderRefundPoints = seed.SenderRefundPoints,
            },
            RecipientIds = detail.RecipientIds,
            Legacy = detail.Legacy,
            Gesture = detail.Gesture,
            SenderGesture = detail.SenderGesture,
        };
    }

    private static RedPacketDetailData CreateDetailFromClaimSeed(RedPacketClaimResultData seed) =>
        new()
        {
            Id = seed.Id,
            Type = RedPacketRules.TypeRockPaperScissors,
            Count = 1,
            Got = 1,
            CurrentUserClaim = new RedPacketCurrentUserClaimDto
            {
                Amount = seed.Amount,
                ClaimedAt = seed.ClaimedAt,
                Gesture = seed.Gesture,
                Outcome = seed.Outcome,
                SenderRefundPoints = seed.SenderRefundPoints,
            },
        };

    private void ShowAmount(int amount)
    {
        ResultPanel.Visibility = Visibility.Visible;
        AmountText.Text = FormatSigned(amount);
        AmountCaption.Text = amount < 0 ? "本次扣除积分" : amount == 0 ? "本次未领到积分" : "已存入积分";
    }

    private void ApplySkin(RedPacketSkin skin, bool muted)
    {
        EnvelopeBorder.Background = muted ? skin.MutedGradient : skin.CardGradient;
        AmountText.Foreground = Brushes.White;
        TypeText.Foreground = muted ? skin.MutedSubtitleBrush : skin.SubtitleBrush;
        RpsOutcomeText.Foreground = Brushes.White;
    }

    private void EnvelopeBorder_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        EnvelopeBorder.Clip = new RectangleGeometry(
            new Rect(EnvelopeBorder.RenderSize),
            18,
            18);
    }

    private void FitToContent()
    {
        SizeToContent = SizeToContent.Manual;
        UpdateLayout();
        SizeToContent = SizeToContent.WidthAndHeight;
        UpdateLayout();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private static ClaimRow CreateClaimRow(RedPacketClaimDto claim, bool rps)
    {
        var amount = rps ? RedPacketRules.SignedClaimerAmount(claim.Amount, claim.Outcome) : claim.Amount;
        var detail = string.Empty;
        if (rps)
        {
            var gesture = RedPacketRules.GestureShortName(claim.Gesture);
            var outcome = RedPacketRules.OutcomeName(claim.Outcome);
            detail = string.IsNullOrWhiteSpace(outcome) ? gesture : $"{gesture} · {outcome}";
        }

        return new ClaimRow
        {
            DisplayName = ResolveDisplayName(claim.User) ?? "未知用户",
            AmountText = FormatSigned(amount),
            AmountBrush = amount < 0
                ? new SolidColorBrush(Color.FromRgb(0xB4, 0x3A, 0x2A))
                : new SolidColorBrush(Color.FromRgb(0xC4, 0x45, 0x2A)),
            DetailText = detail,
        };
    }

    private static string FormatSigned(int amount) =>
        amount > 0 ? $"+{amount}" : amount.ToString();

    private static string? ResolveDisplayName(RedPacketUserDto? user)
    {
        if (user is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(user.UserNickname))
        {
            return user.UserNickname.Trim();
        }

        return string.IsNullOrWhiteSpace(user.UserName) ? null : user.UserName.Trim();
    }

    private sealed class ClaimRow
    {
        public required string DisplayName { get; init; }

        public required string AmountText { get; init; }

        public required Brush AmountBrush { get; init; }

        public string DetailText { get; init; } = string.Empty;
    }
}
