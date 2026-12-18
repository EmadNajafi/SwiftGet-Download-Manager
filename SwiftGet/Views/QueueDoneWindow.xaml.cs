using System.Windows;
using System.Windows.Controls;
using SwiftGet.Core;
using SwiftGet.Models;

namespace SwiftGet.Views;

/// <summary>One summary when a whole queue has finished, instead of a window for every file.</summary>
public partial class QueueDoneWindow : Window
{
    readonly List<IGrouping<string, DownloadItem>> _folders;

    public Guid QueueId { get; }

    public QueueDoneWindow(DownloadQueue queue, IReadOnlyList<DownloadItem> completed, IReadOnlyList<DownloadItem> failed)
    {
        InitializeComponent();
        Icon = AppIcon.ImageSource;
        QueueId = queue.Id;
        HeaderText.Text = Loc.F("NotifyQueueDoneNamed", queue.DisplayName);
        SummaryText.Text = Summary(completed.Count, failed.Count);

        _folders = completed.GroupBy(i => i.SaveFolder, StringComparer.OrdinalIgnoreCase).ToList();
        FolderButton.Visibility = _folders.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        if (failed.Count > 0)
        {
            Badge.SetResourceReference(Border.BackgroundProperty, "WarningSoft");
            BadgeGlyph.SetResourceReference(TextBlock.ForegroundProperty, "Warning");
            BadgeGlyph.Text = "\uE7BA";
            FailedList.ItemsSource = failed;
            FailedBorder.Visibility = Visibility.Visible;
        }
        CornerStack.Attach(this);
    }

    /// <summary>"11 files downloaded, 1 failed".</summary>
    public static string Summary(int completed, int failed) =>
        failed == 0 ? Loc.F("QueueDoneOk", completed)
        : completed == 0 ? Loc.F("QueueDoneFailed", failed)
        : Loc.F("QueueDoneMixed", completed, failed);

    void Folder_Click(object sender, RoutedEventArgs e)
    {
        if (_folders.Count == 1) { OpenFolder(_folders[0]); return; }
        // the files went to several folders: let the user pick one
        var menu = new ContextMenu { PlacementTarget = FolderButton, Placement = System.Windows.Controls.Primitives.PlacementMode.Top };
        foreach (var g in _folders)
        {
            var mi = new MenuItem { Header = new TextBlock { Text = g.Key } };   // a TextBlock keeps "_" in folder names
            mi.Click += (_, _) => OpenFolder(g);
            menu.Items.Add(mi);
        }
        menu.IsOpen = true;
    }

    void OpenFolder(IGrouping<string, DownloadItem> g)
    {
        Shell.ShowInFolder(g.Last().FullPath, g.Key);
        Close();
    }

    void Close_Click(object sender, RoutedEventArgs e) => Close();
}
