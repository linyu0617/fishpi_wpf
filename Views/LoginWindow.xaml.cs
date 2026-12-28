using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FishPi.Desktop.ViewModels;

namespace FishPi.Desktop.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;
    private bool _syncingPassword;

    public LoginWindow(LoginViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;

        viewModel.SetPasswordProvider(GetCurrentPassword);
        if (!string.IsNullOrEmpty(viewModel.InitialPassword))
        {
            PasswordBox.Password = viewModel.InitialPassword;
            PasswordTextBox.Text = viewModel.InitialPassword;
        }

        viewModel.NotifyPasswordChanged(GetCurrentPassword());

        viewModel.CloseRequested += OnCloseRequested;
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LoginViewModel.IsPasswordVisible))
            {
                SyncPasswordFields();
            }
            else if (e.PropertyName == nameof(LoginViewModel.IsEditingUserName) && viewModel.IsEditingUserName)
            {
                Dispatcher.BeginInvoke(() => UserNameBox.Focus());
            }
        };

        Loaded += OnLoadedAsync;
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoadedAsync;
        await _viewModel.InitializeCommand.ExecuteAsync(null);
    }

    private void OnCloseRequested(bool success)
    {
        DialogResult = success;
        Close();
    }

    private string GetCurrentPassword() =>
        _viewModel.IsPasswordVisible ? PasswordTextBox.Text : PasswordBox.Password;

    private void SyncPasswordFields()
    {
        if (_syncingPassword)
        {
            return;
        }

        _syncingPassword = true;
        try
        {
            if (_viewModel.IsPasswordVisible)
            {
                PasswordTextBox.Text = PasswordBox.Password;
                PasswordTextBox.Focus();
                PasswordTextBox.CaretIndex = PasswordTextBox.Text.Length;
            }
            else
            {
                PasswordBox.Password = PasswordTextBox.Text;
                PasswordBox.Focus();
            }
        }
        finally
        {
            _syncingPassword = false;
        }

        _viewModel.NotifyPasswordChanged(GetCurrentPassword());
    }

    private void PasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_syncingPassword || _viewModel.IsPasswordVisible)
        {
            return;
        }

        _viewModel.NotifyPasswordChanged(PasswordBox.Password);
    }

    private void PasswordTextBox_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingPassword || !_viewModel.IsPasswordVisible)
        {
            return;
        }

        _viewModel.NotifyPasswordChanged(PasswordTextBox.Text);
    }

    private void UserNameBox_OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_viewModel.UserName))
        {
            _viewModel.IsEditingUserName = false;
        }
    }

    private void DragRegion_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1)
        {
            try
            {
                DragMove();
            }
            catch
            {
                // 拖动过程中偶发异常可忽略。
            }
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e) =>
        _viewModel.StatusMessage = string.Empty;

    private void ForgotPassword_OnClick(object sender, MouseButtonEventArgs e) =>
        _viewModel.StatusMessage = "请前往摸鱼派网站重置密码。";

    private void OtherAuth_OnClick(object sender, MouseButtonEventArgs e) =>
        _viewModel.StatusMessage = "暂仅支持账号密码登录。";

    private void Register_OnClick(object sender, MouseButtonEventArgs e) =>
        _viewModel.StatusMessage = "请前往摸鱼派网站注册。";

    private void Enterprise_OnClick(object sender, MouseButtonEventArgs e) =>
        _viewModel.StatusMessage = "企业账号请使用普通账号登录。";
}