using System.Windows;
using FishPi.Desktop.Infrastructure;
using FishPi.Desktop.Services.Media;
using FishPi.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FishPi.Desktop;

public partial class App : Application
{
    private readonly IHost _host;

    public App()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(static services => services.AddFishPiDesktop())
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        // 登录窗 ShowDialog 关闭的瞬间若尚无其它窗口，默认 OnLastWindowClose 会直接结束进程。
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        await _host.StartAsync();

        ChatImageLoader.Initialize(_host.Services.GetRequiredService<ChatImageLoader>());

        var loginWindow = _host.Services.GetRequiredService<LoginWindow>();
        var loginOk = loginWindow.ShowDialog() == true;
        if (!loginOk)
        {
            Shutdown();
            return;
        }

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Closed += (_, _) => Shutdown();
        MainWindow = mainWindow;
        mainWindow.Show();

        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync();
        _host.Dispose();

        base.OnExit(e);
    }
}