using System.Windows;

namespace FishPi.Desktop.Views.Dialogs;

public partial class ScheduleSendWindow : Window
{
    private int _hour;
    private int _minute;

    public ScheduleSendWindow(Window? owner)
    {
        Owner = owner;
        InitializeComponent();
        var suggested = DateTime.Now.AddMinutes(1);
        _hour = suggested.Hour;
        _minute = suggested.Minute;
        RefreshTimeDisplay();
    }

    public DateTime SelectedSendTimeLocal { get; private set; }

    private void RefreshTimeDisplay()
    {
        HourText.Text = _hour.ToString("00");
        MinuteText.Text = _minute.ToString("00");
    }

    private void HourUpButton_Click(object sender, RoutedEventArgs e)
    {
        _hour = (_hour + 1) % 24;
        RefreshTimeDisplay();
    }

    private void HourDownButton_Click(object sender, RoutedEventArgs e)
    {
        _hour = (_hour + 23) % 24;
        RefreshTimeDisplay();
    }

    private void MinuteUpButton_Click(object sender, RoutedEventArgs e)
    {
        _minute = (_minute + 1) % 60;
        RefreshTimeDisplay();
    }

    private void MinuteDownButton_Click(object sender, RoutedEventArgs e)
    {
        _minute = (_minute + 59) % 60;
        RefreshTimeDisplay();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;

        var candidate = DateTime.Today.AddHours(_hour).AddMinutes(_minute);
        if (candidate <= DateTime.Now)
        {
            ShowError("定时发送时间须晚于当前时间。");
            return;
        }

        SelectedSendTimeLocal = candidate;
        DialogResult = true;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}