using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using FishPi.Desktop.Helpers;
using FishPi.Desktop.Models.Chat;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.User;

namespace FishPi.Desktop.Views.Dialogs;

public partial class SendRedPacketWindow : Window
{
    private readonly IFishPiChatService _chatService;
    private readonly IFishPiUserService _userService;
    private readonly string? _currentUserId;
    private readonly string? _currentUserName;
    private readonly IReadOnlyDictionary<string, string> _nicknameHints;
    private readonly ObservableCollection<RedPacketRecipient> _recipients = new();
    private readonly ObservableCollection<RedPacketRecipient> _onlineUsers = new();
    private readonly ICollectionView _onlineUsersView;
    private string _type = RedPacketRules.TypeRandom;
    private int? _gesture;
    private bool _loadingOnline;
    private bool _uiReady;

    public SendRedPacketWindow(
        Window? owner,
        IFishPiChatService chatService,
        IFishPiUserService userService,
        string? currentUserId,
        string? currentUserName,
        IReadOnlyDictionary<string, string>? nicknameHints = null)
    {
        Owner = owner;
        _chatService = chatService;
        _userService = userService;
        _currentUserId = currentUserId;
        _currentUserName = currentUserName;
        _nicknameHints = nicknameHints ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        InitializeComponent();
        SelectedRecipientsList.ItemsSource = _recipients;
        _onlineUsersView = CollectionViewSource.GetDefaultView(_onlineUsers);
        _onlineUsersView.Filter = FilterOnlineUser;
        OnlineUsersList.ItemsSource = _onlineUsersView;
        _uiReady = true;
        ApplyTypeUi();
        RefreshPreview();
        Loaded += async (_, _) => await LoadOnlineUsersAsync().ConfigureAwait(true);
    }

    public RedPacketCreateRequest? ResultRequest { get; private set; }

    private void TypeTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string type })
        {
            _type = type;
            ApplyTypeUi();
            RefreshPreview();
        }
    }

    private void Field_Changed(object sender, RoutedEventArgs e)
    {
        if (!_uiReady)
        {
            return;
        }

        RefreshPreview();
    }

    private void ApplyTypeUi()
    {
        PaintTab(RandomTab, _type == RedPacketRules.TypeRandom);
        PaintTab(AverageTab, _type == RedPacketRules.TypeAverage);
        PaintTab(SpecifyTab, _type == RedPacketRules.TypeSpecify);
        PaintTab(HeartbeatTab, _type == RedPacketRules.TypeHeartbeat);
        PaintTab(RockPaperScissorsTab, _type == RedPacketRules.TypeRockPaperScissors);

        var specify = _type == RedPacketRules.TypeSpecify;
        var heartbeat = _type == RedPacketRules.TypeHeartbeat;
        var rps = _type == RedPacketRules.TypeRockPaperScissors;
        RecipientPanel.Visibility = specify ? Visibility.Visible : Visibility.Collapsed;
        CountPanel.Visibility = specify || rps ? Visibility.Collapsed : Visibility.Visible;
        CountBox.IsEnabled = !specify && !rps;
        CountLabel.Text = "红包个数";
        GesturePanel.Visibility = rps ? Visibility.Visible : Visibility.Collapsed;
        MoneyLabel.Text = _type is RedPacketRules.TypeAverage or RedPacketRules.TypeSpecify
            ? "单个金额"
            : "总金额";

        TypeHintText.Text = _type switch
        {
            RedPacketRules.TypeAverage => "普通红包按单个金额平分，发出后按份数扣积分。",
            RedPacketRules.TypeSpecify => "专属红包一次只能发给一个人，按单个金额支付。",
            RedPacketRules.TypeHeartbeat => "心跳红包至少 5 份，可能开出负积分。",
            RedPacketRules.TypeRockPaperScissors => "猜拳红包固定 1 份，你先出拳。别人在卡片上直接出拳领取。",
            _ => "拼手气红包按总额随机分配，可能领到 0 积分。",
        };

        if (heartbeat && (!int.TryParse(CountBox.Text, out var count) || count < RedPacketRules.HeartbeatMinCount))
        {
            CountBox.Text = RedPacketRules.HeartbeatMinCount.ToString();
        }

        if (specify || rps)
        {
            CountBox.Text = "1";
        }

        if (rps && (!int.TryParse(MoneyBox.Text, out var money) || money < RedPacketRules.RockPaperScissorsMinMoney))
        {
            MoneyBox.Text = RedPacketRules.RockPaperScissorsMinMoney.ToString();
        }

        if (rps && string.Equals(MessageBox.Text, RedPacketRules.DefaultMessage, StringComparison.Ordinal))
        {
            MessageBox.Text = "石头剪刀布！";
        }

        PaintGestureButtons();
        ApplyDialogSkin(RedPacketSkin.For(_type));
    }

    private void GestureButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && int.TryParse(tag, out var gesture))
        {
            _gesture = gesture;
            PaintGestureButtons();
            RefreshPreview();
        }
    }

    private void PaintGestureButtons()
    {
        PaintGestureButton(GestureRockButton, _gesture == RedPacketRules.GestureRock);
        PaintGestureButton(GestureScissorsButton, _gesture == RedPacketRules.GestureScissors);
        PaintGestureButton(GesturePaperButton, _gesture == RedPacketRules.GesturePaper);
    }

    private void PaintGestureButton(Button button, bool selected)
    {
        var skin = RedPacketSkin.RockPaperScissors;
        button.Background = selected ? skin.CardBrush : new SolidColorBrush(Color.FromRgb(0x2C, 0x2D, 0x33));
        button.Foreground = selected ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xBE, 0xBE, 0xC0));
        button.BorderThickness = new Thickness(0);
    }

    private void ApplyDialogSkin(RedPacketSkin skin)
    {
        HeaderBorder.Background = skin.CardGradient;
        HeaderGlyph.Background = skin.AccentBrush;
        HeaderGlyphText.Text = skin.Glyph;
        HeaderGlyphText.Foreground = skin.IconForegroundBrush;
        HeaderTypeText.Text = $"{RedPacketRules.DisplayName(_type)} · 仅大厅可用";
        HeaderTypeText.Foreground = skin.SubtitleBrush;
        DialogBorder.BorderBrush = skin.CardDeepBrush;
        CostPreviewText.Foreground = skin.AccentBrush;
        SendButton.Background = skin.CardBrush;
        AddRecipientButton.Background = skin.CardDeepBrush;
        MoneyBox.BorderBrush = skin.CardBrush;
        CountBox.BorderBrush = skin.CardBrush;
        MessageBox.BorderBrush = skin.CardBrush;
        RecipientNameBox.BorderBrush = skin.CardBrush;
    }

    private void PaintTab(Button button, bool selected)
    {
        var skin = RedPacketSkin.For(button.Tag as string);
        button.Background = selected
            ? skin.CardBrush
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x2C, 0x2D, 0x33));
        button.Foreground = selected
            ? System.Windows.Media.Brushes.White
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xBE, 0xBE, 0xC0));
    }

    private async Task LoadOnlineUsersAsync()
    {
        if (_loadingOnline)
        {
            return;
        }

        _loadingOnline = true;
        try
        {
            var users = await _chatService.GetOnlineUsersAsync().ConfigureAwait(true);
            _onlineUsers.Clear();
            foreach (var user in users)
            {
                var id = FirstNonEmpty(user.Id, user.OId);
                var userName = user.UserName?.Trim();
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(userName))
                {
                    continue;
                }

                if (IsSelf(id, userName))
                {
                    continue;
                }

                _onlineUsers.Add(CreateRecipient(id, userName, user.EffectiveNickname));
            }

            await FillMissingNicknamesAsync().ConfigureAwait(true);
        }
        catch
        {
            // 在线列表失败时仍可按用户名添加。
        }
        finally
        {
            _loadingOnline = false;
        }
    }

    private async Task FillMissingNicknamesAsync()
    {
        var pending = _onlineUsers
            .Where(user => string.Equals(user.DisplayName, user.UserName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (pending.Count == 0)
        {
            return;
        }

        using var gate = new SemaphoreSlim(4);
        var tasks = pending.Select(async user =>
        {
            await gate.WaitAsync().ConfigureAwait(true);
            try
            {
                var profile = await _userService.GetPublicUserAsync(user.UserName).ConfigureAwait(true);
                var nickname = profile?.UserNickname?.Trim();
                if (string.IsNullOrWhiteSpace(nickname) ||
                    string.Equals(nickname, user.UserName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                ReplaceOnlineUser(user, CreateRecipient(user.Id, user.UserName, nickname));
                _onlineUsersView.Refresh();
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

    private void ReplaceOnlineUser(RedPacketRecipient oldUser, RedPacketRecipient nextUser)
    {
        var index = _onlineUsers.IndexOf(oldUser);
        if (index >= 0)
        {
            _onlineUsers[index] = nextUser;
        }
    }

    private RedPacketRecipient CreateRecipient(string id, string userName, string? nickname)
    {
        var display = nickname?.Trim();
        if (string.IsNullOrWhiteSpace(display) &&
            _nicknameHints.TryGetValue(userName, out var hinted) &&
            !string.IsNullOrWhiteSpace(hinted))
        {
            display = hinted.Trim();
        }

        if (string.IsNullOrWhiteSpace(display))
        {
            display = userName;
        }

        return new RedPacketRecipient
        {
            Id = id,
            UserName = userName,
            DisplayName = display,
        };
    }

    private void RecipientQuery_Changed(object sender, TextChangedEventArgs e)
    {
        if (!_uiReady)
        {
            return;
        }

        _onlineUsersView.Refresh();
    }

    private bool FilterOnlineUser(object item)
    {
        if (item is not RedPacketRecipient user)
        {
            return false;
        }

        var query = RecipientNameBox?.Text?.Trim() ?? string.Empty;
        if (query.Length == 0)
        {
            return true;
        }

        return ContainsIgnoreCase(user.DisplayName, query) ||
               ContainsIgnoreCase(user.UserName, query) ||
               ContainsIgnoreCase(user.ListLabel, query);
    }

    private async void AddRecipientButton_Click(object sender, RoutedEventArgs e)
    {
        var name = RecipientNameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowError("请输入昵称或用户名。");
            return;
        }

        var matches = _onlineUsers.Where(u => FilterOnlineUser(u)).ToList();
        var exact = matches.FirstOrDefault(u =>
            string.Equals(u.UserName, name, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.DisplayName, name, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            TryAddRecipient(exact);
            RecipientNameBox.Clear();
            return;
        }

        if (matches.Count == 1)
        {
            TryAddRecipient(matches[0]);
            RecipientNameBox.Clear();
            return;
        }

        if (matches.Count > 1)
        {
            ShowError("匹配到多位成员，请从列表中点选。");
            return;
        }

        var profile = await _userService.GetPublicUserAsync(name).ConfigureAwait(true);
        var id = FirstNonEmpty(profile?.Id, profile?.OId);
        var userName = profile?.UserName?.Trim();
        if (profile is null || string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(userName))
        {
            ShowError("找不到该用户。");
            return;
        }

        if (IsSelf(id, userName))
        {
            ShowError("不能把专属红包发给自己。");
            return;
        }

        TryAddRecipient(CreateRecipient(id, userName, profile.UserNickname));
        RecipientNameBox.Clear();
    }

    private void OnlineUserButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RedPacketRecipient recipient })
        {
            TryAddRecipient(recipient);
        }
    }

    private void RemoveRecipientButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: RedPacketRecipient recipient })
        {
            _recipients.Remove(recipient);
            CountBox.Text = "1";
            RefreshPreview();
        }
    }

    private void TryAddRecipient(RedPacketRecipient recipient)
    {
        _recipients.Clear();
        _recipients.Add(recipient);
        CountBox.Text = "1";
        ErrorText.Visibility = Visibility.Collapsed;
        RefreshPreview();
    }

    private static bool ContainsIgnoreCase(string? source, string query) =>
        !string.IsNullOrWhiteSpace(source) &&
        source.Contains(query, StringComparison.OrdinalIgnoreCase);

    private void RefreshPreview()
    {
        if (!_uiReady || CostPreviewText is null)
        {
            return;
        }

        if (!TryReadNumbers(out var money, out var count))
        {
            CostPreviewText.Text = "请填写有效的金额和个数。";
            return;
        }

        var settlement = RedPacketRules.EstimateSettlement(_type, money, count, _recipients.Count);
        CostPreviewText.Text =
            $"预计支付 {RedPacketRules.FormatPoints(settlement.Principal)} 积分，税额约 {RedPacketRules.FormatPoints(settlement.Tax)}，奖池 {RedPacketRules.FormatPoints(settlement.Pool)}。VIP4 免税以实际结算为准。";
    }

    private void SendButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        if (!TryReadNumbers(out var money, out var count))
        {
            ShowError("请填写有效的金额和个数。");
            return;
        }

        var message = RedPacketRules.SanitizeMessage(MessageBox.Text);
        if (string.IsNullOrWhiteSpace(message))
        {
            message = RedPacketRules.DefaultMessage;
        }

        var recipientIds = _type == RedPacketRules.TypeSpecify
            ? _recipients.Select(r => r.Id).ToList()
            : null;
        var riskType = RedPacketRules.RequiresRiskAcceptance(_type);
        var riskAccepted = riskType;
        var gesture = _type == RedPacketRules.TypeRockPaperScissors ? _gesture : null;
        var error = RedPacketRules.ValidateCreate(_type, money, count, recipientIds, MessageBox.Text, riskAccepted, gesture);
        if (error is not null)
        {
            ShowError(error);
            return;
        }

        ResultRequest = new RedPacketCreateRequest
        {
            Type = _type,
            Money = money,
            Count = _type == RedPacketRules.TypeSpecify ? null : count,
            RecipientIds = recipientIds,
            Message = message,
            RiskAccepted = riskType ? true : null,
            Gesture = gesture,
        };
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private bool TryReadNumbers(out int money, out int count)
    {
        money = 0;
        count = _type == RedPacketRules.TypeSpecify ? _recipients.Count : 0;
        if (MoneyBox is null || CountBox is null)
        {
            return false;
        }

        if (!int.TryParse(MoneyBox.Text.Trim(), out money))
        {
            return false;
        }

        if (_type == RedPacketRules.TypeSpecify)
        {
            return true;
        }

        if (_type == RedPacketRules.TypeRockPaperScissors)
        {
            count = 1;
            return true;
        }

        return int.TryParse(CountBox.Text.Trim(), out count);
    }

    private bool IsSelf(string id, string userName) =>
        (!string.IsNullOrWhiteSpace(_currentUserId) && string.Equals(id, _currentUserId, StringComparison.Ordinal)) ||
        (!string.IsNullOrWhiteSpace(_currentUserName) &&
         string.Equals(userName, _currentUserName, StringComparison.OrdinalIgnoreCase));

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }
}
