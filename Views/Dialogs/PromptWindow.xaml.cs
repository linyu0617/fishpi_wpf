using System.Windows;
using System.Windows.Input;

namespace FishPi.Desktop.Views.Dialogs;

public partial class PromptWindow : Window
{
    public PromptWindow(string initialText, string title)
    {
        InitializeComponent();
        TitleText.Text = title;
        InputBox.Text = initialText;
        InputBox.SelectAll();

        OkButton.Click += (_, _) => Confirm();
        CancelButton.Click += (_, _) =>
        {
            DialogResult = false;
            Close();
        };

        Loaded += (_, _) =>
        {
            InputBox.Focus();
            Keyboard.Focus(InputBox);
        };
    }

    public string ResultText => InputBox.Text.Trim();

    private void Confirm()
    {
        if (string.IsNullOrWhiteSpace(InputBox.Text))
        {
            return;
        }

        DialogResult = true;
        Close();
    }
}