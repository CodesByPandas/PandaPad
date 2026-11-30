using System.Windows;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>Asks for one piece of text, checked as it's typed.</summary>
public partial class TextPromptWindow : FluentWindow
{
    private readonly Func<string, bool> _isValid;
    private readonly bool _multiline;

    /// <param name="multiline">Several lines (Enter makes a new line); otherwise Enter confirms.</param>
    /// <param name="isValid">Whether the text can be used; empty text never can.</param>
    /// <param name="problem">Shown under the box when the text isn't valid.</param>
    public TextPromptWindow(string title, string hint, string text, bool multiline, Func<string, bool> isValid, string? problem = null, int maxLength = 0)
    {
        InitializeComponent();
        Title = title;
        Bar.Title = title;
        Hint.Text = hint;
        Problem.Text = problem ?? "";
        _isValid = isValid;
        _multiline = multiline;
        if (multiline)
        {
            Input.AcceptsReturn = true;
            Input.AcceptsTab = true;
            Input.TextWrapping = TextWrapping.Wrap;
            Input.MinHeight = 120;
            Input.MaxHeight = 260;
            Input.VerticalScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility.Auto;
            Input.VerticalContentAlignment = VerticalAlignment.Top;
        }
        if (maxLength > 0) Input.MaxLength = maxLength;
        Input.Text = text;
        Loaded += (_, _) =>
        {
            Input.Focus();
            Input.SelectAll();
        };
    }

    /// <summary>The text, after the window returns true.</summary>
    public string Result { get; private set; } = "";

    private bool IsValid => Input.Text.Trim().Length > 0 && _isValid(Input.Text);

    private void OnTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        OkButton.IsEnabled = IsValid;
        Problem.Visibility = IsValid || Input.Text.Trim().Length == 0 || Problem.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (!_multiline && e.Key == Key.Enter && IsValid)
        {
            e.Handled = true;
            OnOk(sender, e);
        }
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (!IsValid) return;
        Result = Input.Text;
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
