using System.Windows;
using System.Windows.Threading;
using SwiftGet.Core;

namespace SwiftGet.Views;

/// <summary>
/// Small notice in the corner after a link to a file was copied. It never takes the keyboard focus
/// and goes away by itself, so copying a link for another reason isn't interrupted.
/// </summary>
public partial class ClipboardOfferWindow : Window
{
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(8) };

    public event Action? DownloadRequested;
    public event Action? NeverRequested;

    public ClipboardOfferWindow(string url)
    {
        InitializeComponent();
        NameText.Text = Format.FileNameFromUrl(url);
        NameText.ToolTip = url;
        CornerStack.Attach(this);
        Loaded += (_, _) => _timer.Start();
        _timer.Tick += (_, _) => Close();
        MouseEnter += (_, _) => _timer.Stop();   // stays while the mouse is over it
        MouseLeave += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }

    void Download_Click(object sender, RoutedEventArgs e) { Close(); DownloadRequested?.Invoke(); }
    void Never_Click(object sender, RoutedEventArgs e) { Close(); NeverRequested?.Invoke(); }
    void Close_Click(object sender, RoutedEventArgs e) => Close();
}
