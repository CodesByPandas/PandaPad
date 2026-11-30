using System.ComponentModel;
using System.Windows;
using PandaPad.Services;
using Wpf.Ui.Controls;

namespace PandaPad.Views;

/// <summary>"Downloading PandaPad 1.0.2…" with a progress bar and Cancel, while an update downloads.</summary>
public partial class UpdateProgressWindow : FluentWindow
{
    private readonly CancellationTokenSource _cancel = new();

    public UpdateProgressWindow(string version)
    {
        InitializeComponent();
        Heading.Text = string.Format(Loc.Instance["UpdateDownloading"], version);
    }

    /// <summary>Cancelled by the Cancel button (or by closing the window).</summary>
    public CancellationToken Cancellation => _cancel.Token;

    /// <summary>How far the download is, 0 to 1.</summary>
    public void Report(double done) => Bar.Value = done;

    private void OnCancel(object sender, RoutedEventArgs e) => _cancel.Cancel();

    protected override void OnClosing(CancelEventArgs e)
    {
        _cancel.Cancel();
        base.OnClosing(e);
    }
}
