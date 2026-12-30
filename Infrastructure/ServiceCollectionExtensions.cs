using FishPi.Desktop.Models.Auth;
using FishPi.Desktop.Options;
using FishPi.Desktop.Services.Api;
using FishPi.Desktop.Services.Auth;
using FishPi.Desktop.Services.Breezemoon;
using FishPi.Desktop.Services.Chat;
using FishPi.Desktop.Services.Emotion;
using FishPi.Desktop.Services.Media;
using FishPi.Desktop.Services.Http;
using FishPi.Desktop.Services.Messages;
using FishPi.Desktop.Services.Notifications;
using FishPi.Desktop.Services.User;
using FishPi.Desktop.ViewModels;
using FishPi.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace FishPi.Desktop.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFishPiDesktop(this IServiceCollection services)
    {
        services.AddSingleton(new FishPiOptions());

        services.AddSingleton<AuthSession>();
        services.AddSingleton<CookieSessionStore>();
        services.AddSingleton<FishPiHttpClientFactory>();
        services.AddSingleton<IFishPiAuthService, FishPiAuthService>();
        services.AddSingleton<AccessTokenCoordinator>();
        services.AddSingleton<FishPiApiClient>();
        services.AddSingleton<IFishPiChatService, FishPiChatService>();
        services.AddSingleton<IFishPiRedPacketService, FishPiRedPacketService>();
        services.AddSingleton<IFishPiPrivateMessageService, FishPiPrivateMessageService>();
        services.AddSingleton<IFishPiNotificationService, FishPiNotificationService>();
        services.AddSingleton<IFishPiUserService, FishPiUserService>();
        services.AddSingleton<IFishPiBreezemoonService, FishPiBreezemoonService>();
        services.AddSingleton<IFishPiEmotionService, FishPiEmotionService>();
        services.AddSingleton<ChatImageLoader>();
        services.AddSingleton<IFishPiUploadService, FishPiUploadService>();

        services.AddSingleton<ComposerEmojiPanelViewModel>();
        services.AddSingleton<ComposerMentionPanelViewModel>();
        services.AddSingleton<ComposerShortcutPanelViewModel>();
        services.AddSingleton<HallSettingsPanelViewModel>();
        services.AddSingleton<BreezemoonPanelViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginWindow>();

        return services;
    }
}