using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Helpers;

/// <summary>客户端使用指南文案（聊天模块 / 功能模块）。</summary>
public static class UserGuideCatalog
{
    public const string ChatModuleTitle = "聊天模块";
    public const string FeatureModuleTitle = "功能模块";

    public static IReadOnlyList<UserGuideSectionViewModel> BuildSections()
    {
        return
        [
            Section(
                "chat-overview",
                ChatModuleTitle,
                "模块说明",
                [
                    "聊天模块包括侧栏「群聊」中的摸鱼派大厅，以及「单聊」中的私信会话。",
                    "在此可以发送消息、查看历史、使用表情与 @ 提及等；与右侧「功能」分组的站内通知相互独立。",
                ]),
            Section(
                "chat-hall",
                ChatModuleTitle,
                "大厅（群聊）",
                [
                    "选择「摸鱼派 · 大厅」进入聊天室公共频道，消息会自动轮询刷新。",
                    "顶部显示当前话题与在线人数；消息支持 Markdown、表情、图片、链接等展示。",
                    "大厅消息不会触发任务栏闪烁或未读角标，避免公共频道刷屏打扰。",
                ],
                bullets:
                [
                    "输入框支持表情面板、@ 提及用户、截图附件与定时发送（▼ 菜单）。",
                    "大厅可发拼手气、普通、专属、心跳和猜拳红包；点击红包卡片即可领取或查看详情。猜拳红包可在卡片右侧直接出拳领取。",
                    "点击他人头像可查看资料卡片；自己的消息显示在右侧。",
                    "鼠标移到他人消息上，气泡右侧会出现 +1；点击后会把这条消息原样再发一次。",
                    "复读旁的引用按钮会把该消息挂到输入框上方；发送时会带上这条引用。",
                    "大厅右上角设置会滑出聊天室设置，可查看在线成员、话题和在线人数。",
                    "右上角清风明月会滑出列表，可分页查看最新内容、发布，并把某条引用到输入框。",
                ]),
            Section(
                "chat-dm",
                ChatModuleTitle,
                "单聊（私信）",
                [
                    "侧栏「单聊」列出会话；角标数字表示未读条数，副标题为最新消息摘要。",
                    "进入某个会话后会加载历史消息，并向后端标记该会话已读。",
                    "窗口不在前台时，若未读数增加，任务栏按钮会闪烁并显示红点提示。",
                    "鼠标移到对方消息上，气泡右侧会出现 +1；点击后会把这条消息原样再发一次。",
                    "右上角清风明月与大厅相同，可查看、发布，并引用到当前私信输入框。",
                ]),
            Section(
                "chat-compose",
                ChatModuleTitle,
                "发送与输入",
                bullets:
                [
                    "发送：有内容时点击发送；无内容时按钮为灰色不可用。",
                    "定时发送：先输入内容，点发送旁 ▼ → 定时发送，选择今天稍后的时刻。",
                    "截图：可作为图片附件上传后随消息发送。",
                    "@：输入 @ 可联想大厅或当前会话中的用户昵称。",
                ]),
            Section(
                "feature-overview",
                FeatureModuleTitle,
                "模块说明",
                [
                    "侧栏「功能」分组对应摸鱼派站内通知（回帖、@我、系统、积分等八个频道）。",
                    "仅查看通知详情，无输入框；展示样式复用消息气泡，但逻辑与聊天轮询分开。",
                ]),
            Section(
                "feature-channels",
                FeatureModuleTitle,
                "八个频道",
                bullets:
                [
                    "回帖：他人评论你的帖子；显示评论者、正文与帖子引用条。",
                    "@我：在帖子或评论中 @ 你；结构同回帖，引用文案为「@我 · …」。",
                    "回复、关注、同城、其他：通用通知样式。",
                    "系统：站点公告，展示发布者与文章预览。",
                    "积分：无头像；正文含「扣除」为红底气泡，获得为绿底气泡。",
                ]),
            Section(
                "feature-display",
                FeatureModuleTitle,
                "展示约定",
                bullets:
                [
                    "回帖 / @我 / 系统：左侧为昵称首字头像，底色 #023F7E；右侧为通知时间与气泡。",
                    "引用条（灰色小字）标出相关帖子标题与作者信息。",
                    "功能通知每条独立显示，不会像聊天室那样连发合并。",
                ]),
            Section(
                "feature-read",
                FeatureModuleTitle,
                "未读与已读",
                [
                    "各频道侧栏角标来自服务器未读计数；打开某一频道并加载列表后，会尝试按类型标记已读并刷新角标。",
                    "标记已读需要账号具备 notifications.write 权限；若角标不消失，请重新登录后再试。",
                    "系统类通知未读增加时，与单聊一样参与任务栏闪烁与红点（大厅除外）。",
                ]),
            Section(
                "nav-tips",
                FeatureModuleTitle,
                "导航与其它",
                bullets:
                [
                    "左侧竖栏「文档」可随时打开本指南；点「消息」返回会话列表与聊天区。",
                    "顶栏刷新按钮可收起分组并清空右侧详情（需再点开会话）。",
                    "置顶、重命名等操作在会话项上右键菜单中。",
                ]),
        ];
    }

    private static UserGuideSectionViewModel Section(
        string key,
        string moduleTitle,
        string title,
        IReadOnlyList<string>? paragraphs = null,
        IReadOnlyList<string>? bullets = null) =>
        new(key, moduleTitle, title, paragraphs ?? Array.Empty<string>(), bullets ?? Array.Empty<string>());
}