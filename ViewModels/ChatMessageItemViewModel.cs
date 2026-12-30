using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;

namespace FishPi.Desktop.ViewModels;

public enum ChatMessageDisplayKind
{
    Text,
    Unavailable,
    RedPacket,
    Weather,
    Music,
}

/// <summary>消息气泡所用表面：聊天模块与功能模块分流。</summary>
public enum MessageBubbleKind
{
    Chat,
    Feature,
}

public sealed partial class ChatMessageItemViewModel : ObservableObject
{
    public ChatMessageItemViewModel(
        string messageId,
        DateTimeOffset? createdAt,
        string authorName,
        string authorAccountKey,
        string? authorLoginName,
        bool isOutgoing,
        ChatMessageDisplayKind kind,
        string previewText,
        IReadOnlyList<ChatMessageSegment>? segments = null,
        string? replyAuthor = null,
        string? replyPreview = null,
        string? clientTag = null,
        string? cardTitle = null,
        string? cardDetail = null,
        string? messageTimeText = null,
        MessageBubbleKind bubbleKind = MessageBubbleKind.Chat,
        string? avatarBackground = null,
        bool hideAvatarAndAuthorHeader = false,
        string? featureBubbleFill = null,
        string? featureBubbleForeground = null,
        bool isPointLedger = false,
        RedPacketCardSnapshot? redPacket = null,
        string? repeatContent = null)
    {
        MessageId = messageId;
        CreatedAt = createdAt;
        _messageTimeTextOverride = string.IsNullOrWhiteSpace(messageTimeText) ? null : messageTimeText.Trim();
        AuthorName = authorName;
        AuthorAccountKey = authorAccountKey;
        AuthorLoginName = authorLoginName;
        IsOutgoing = isOutgoing;
        BubbleKind = bubbleKind;
        AvatarText = NavProfileDisplay.GetAvatarInitial(authorName);
        AvatarBackground = string.IsNullOrWhiteSpace(avatarBackground)
            ? ChatUiConstants.ChatAvatarBackground
            : avatarBackground.Trim();
        Kind = kind;
        DisplayText = previewText;
        RepeatContent = string.IsNullOrWhiteSpace(repeatContent) ? null : repeatContent.Trim();
        ReplyAuthor = replyAuthor;
        ReplyPreview = replyPreview;
        ClientTag = clientTag;
        CardTitle = cardTitle;
        CardDetail = cardDetail;
        IsPointLedger = isPointLedger;
        ShowAvatar = !hideAvatarAndAuthorHeader;
        ShowAuthorHeader = !hideAvatarAndAuthorHeader;
        FeatureBubbleFill = string.IsNullOrWhiteSpace(featureBubbleFill)
            ? ChatUiConstants.FeatureBubbleFillDefault
            : featureBubbleFill.Trim();
        FeatureBubbleForeground = string.IsNullOrWhiteSpace(featureBubbleForeground)
            ? ChatUiConstants.FeatureBubbleForegroundDefault
            : featureBubbleForeground.Trim();

        foreach (var segment in segments ?? Array.Empty<ChatMessageSegment>())
        {
            Segments.Add(segment);
        }

        if (redPacket is not null)
        {
            ApplyRedPacketSnapshot(redPacket);
        }
    }

    public string MessageId { get; }

    public DateTimeOffset? CreatedAt { get; }

    public string AuthorName { get; }

    /// <summary>用于连发合并（通常为 userName）。</summary>
    public string AuthorAccountKey { get; }

    public string? AuthorLoginName { get; }

    public bool IsOutgoing { get; }

    public bool ShowAvatar { get; set; }

    public bool ShowAuthorHeader { get; set; }

    public string AvatarText { get; }

    public MessageBubbleKind BubbleKind { get; }

    /// <summary>功能模块：仿钉钉首字头像底色（按评论者账号稳定取色）。</summary>
    public string AvatarBackground { get; }

    public bool IsFeatureBubble => BubbleKind == MessageBubbleKind.Feature;

    public bool IsPointLedger { get; }

    public string FeatureBubbleFill { get; }

    public string FeatureBubbleForeground { get; }

    public bool ShowFeatureTimestampOnly =>
        !ShowAuthorHeader && !string.IsNullOrWhiteSpace(MessageTimeText);

    public ChatMessageDisplayKind Kind { get; }

    /// <summary>会话列表预览等使用的单行摘要。</summary>
    public string DisplayText { get; }

    /// <summary>一键复读时发送的原文（Markdown）。</summary>
    public string? RepeatContent { get; }

    public bool CanRepeat =>
        BubbleKind == MessageBubbleKind.Chat
        && Kind == ChatMessageDisplayKind.Text
        && !IsOutgoing
        && !string.IsNullOrWhiteSpace(RepeatContent);

    public bool CanQuote =>
        BubbleKind == MessageBubbleKind.Chat
        && Kind != ChatMessageDisplayKind.Unavailable
        && !string.IsNullOrWhiteSpace(MessageId);

    public string QuotePreview
    {
        get
        {
            var text = !string.IsNullOrWhiteSpace(RepeatContent)
                ? RepeatContent
                : DisplayText;
            text = text.ReplaceLineEndings(" ").Trim();
            return text.Length <= 80 ? text : text[..80] + "…";
        }
    }

    public string? ReplyAuthor { get; }

    public string? ReplyPreview { get; }

    public bool HasReply => !string.IsNullOrWhiteSpace(ReplyPreview);

    public string ReplyHeader => string.IsNullOrWhiteSpace(ReplyAuthor)
        ? "引用："
        : $"{ReplyAuthor}：";

    private readonly string? _messageTimeTextOverride;

    public string MessageTimeText =>
        _messageTimeTextOverride ?? SessionListTimeFormat.FormatLastMessageTime(CreatedAt);

    public string? ClientTag { get; }

    public string? CardTitle { get; }

    public string? CardDetail { get; }

    public bool IsRedPacketKind => Kind == ChatMessageDisplayKind.RedPacket;

    public bool IsGenericCardKind => Kind is ChatMessageDisplayKind.Weather or ChatMessageDisplayKind.Music;

    public bool IsCardKind => IsRedPacketKind || IsGenericCardKind;

    [ObservableProperty]
    private string _redPacketType = "unknown";

    [ObservableProperty]
    private string _redPacketMessage = RedPacketRules.DefaultMessage;

    [ObservableProperty]
    private string _redPacketTypeName = "红包";

    [ObservableProperty]
    private string _redPacketStakeText = string.Empty;

    [ObservableProperty]
    private string _redPacketFooterText = "领取红包";

    [ObservableProperty]
    private int _redPacketCount;

    [ObservableProperty]
    private int _redPacketGot;

    [ObservableProperty]
    private bool _redPacketClaimedBySelf;

    [ObservableProperty]
    private bool _redPacketFinished;

    public bool IsRedPacketMuted => RedPacketClaimedBySelf || RedPacketFinished;

    public bool IsRockPaperScissorsPacket =>
        string.Equals(RedPacketType, RedPacketRules.TypeRockPaperScissors, StringComparison.OrdinalIgnoreCase);

    public bool ShowRockPaperScissorsGestures =>
        IsRockPaperScissorsPacket && !IsOutgoing && !IsRedPacketMuted;

    public double RedPacketCardWidth => ShowRockPaperScissorsGestures ? 328 : 248;

    [ObservableProperty]
    private string _redPacketGlyph = "红";

    [ObservableProperty]
    private Brush _redPacketCardBrush = RedPacketSkin.Random.CardGradient;

    [ObservableProperty]
    private Brush _redPacketMutedBrush = RedPacketSkin.Random.MutedGradient;

    [ObservableProperty]
    private Brush _redPacketBubbleBrush = RedPacketSkin.Random.CardGradient;

    [ObservableProperty]
    private Brush _redPacketFooterBrush = RedPacketSkin.Random.FooterBrush;

    [ObservableProperty]
    private Brush _redPacketAccentBrush = RedPacketSkin.Random.AccentBrush;

    [ObservableProperty]
    private Brush _redPacketIconForegroundBrush = RedPacketSkin.Random.IconForegroundBrush;

    [ObservableProperty]
    private Brush _redPacketSubtitleBrush = RedPacketSkin.Random.SubtitleBrush;

    public ObservableCollection<ChatMessageSegment> Segments { get; } = new();

    private int? _redPacketMoney;
    private int? _redPacketPoolPoints;

    public void ApplyRedPacketSnapshot(RedPacketCardSnapshot snapshot)
    {
        RedPacketType = string.IsNullOrWhiteSpace(snapshot.Type) ? "unknown" : snapshot.Type.Trim();
        RedPacketMessage = string.IsNullOrWhiteSpace(snapshot.Message)
            ? RedPacketRules.DefaultMessage
            : snapshot.Message.Trim();
        _redPacketMoney = snapshot.Money ?? _redPacketMoney;
        _redPacketPoolPoints = snapshot.PoolPoints ?? _redPacketPoolPoints;
        RedPacketCount = Math.Max(0, snapshot.Count);
        RedPacketGot = Math.Max(0, snapshot.Got);
        RedPacketFinished = RedPacketCount > 0 && RedPacketGot >= RedPacketCount;
        RefreshRedPacketLabels();
    }

    public void ApplyRedPacketDetail(RedPacketDetailData detail)
    {
        ApplyRedPacketSnapshot(new RedPacketCardSnapshot
        {
            Type = detail.Type ?? RedPacketType,
            Message = detail.Message ?? RedPacketMessage,
            Money = detail.Money,
            PoolPoints = detail.PoolPoints,
            Count = detail.Count,
            Got = detail.Got,
            SkinId = detail.RedPacketSkinId,
        });
        RedPacketClaimedBySelf = detail.CurrentUserClaim is not null;
        RefreshRedPacketLabels();
    }

    public void MarkRedPacketClaimed()
    {
        RedPacketClaimedBySelf = true;
        if (RedPacketCount > 0 && RedPacketGot < RedPacketCount)
        {
            RedPacketGot += 1;
        }

        RedPacketFinished = RedPacketCount > 0 && RedPacketGot >= RedPacketCount;
        RefreshRedPacketLabels();
    }

    partial void OnRedPacketClaimedBySelfChanged(bool value) => RefreshRedPacketLabels();

    partial void OnRedPacketFinishedChanged(bool value) => RefreshRedPacketLabels();

    private void RefreshRedPacketLabels()
    {
        RedPacketTypeName = RedPacketRules.DisplayName(RedPacketType);
        RedPacketStakeText = IsRockPaperScissorsPacket
            ? RedPacketRules.FormatRockPaperScissorsStake(_redPacketPoolPoints, _redPacketMoney)
            : string.Empty;
        RedPacketFooterText = RedPacketClaimedBySelf
            ? "已领取"
            : RedPacketFinished
                ? "已被领完"
                : IsRockPaperScissorsPacket && !IsOutgoing
                    ? "点右侧出拳领取"
                    : "领取红包";
        var skin = RedPacketSkin.For(RedPacketType);
        var muted = IsRedPacketMuted;
        RedPacketGlyph = skin.Glyph;
        RedPacketCardBrush = skin.CardGradient;
        RedPacketMutedBrush = skin.MutedGradient;
        RedPacketBubbleBrush = muted ? skin.MutedGradient : skin.CardGradient;
        RedPacketFooterBrush = muted ? skin.MutedFooterBrush : skin.FooterBrush;
        RedPacketAccentBrush = muted ? skin.MutedAccentBrush : skin.AccentBrush;
        RedPacketIconForegroundBrush = muted ? skin.MutedIconForegroundBrush : skin.IconForegroundBrush;
        RedPacketSubtitleBrush = muted ? skin.MutedSubtitleBrush : skin.SubtitleBrush;
        OnPropertyChanged(nameof(IsRedPacketMuted));
        OnPropertyChanged(nameof(IsRockPaperScissorsPacket));
        OnPropertyChanged(nameof(ShowRockPaperScissorsGestures));
        OnPropertyChanged(nameof(RedPacketCardWidth));
    }
}
