using System.Collections.ObjectModel;
using System.Windows;
using SwiftGet.Core;
using SwiftGet.Models;

namespace SwiftGet.Views;

/// <summary>
/// Small window in the corner of the screen when a download finishes. Downloads that finish while it is
/// open are added to it as a list instead of opening more windows.
/// </summary>
public partial class CompleteWindow : Window
{
    readonly ObservableCollection<DownloadItem> _items = new();

    public CompleteWindow(DownloadItem item)
    {
        InitializeComponent();
        Icon = AppIcon.ImageSource;
        List.ItemsSource = _items;
        CornerStack.Attach(this);
        Add(item);
    }

    public void Add(DownloadItem item)
    {
        _items.Remove(item);      // downloaded again while the window is open
        _items.Insert(0, item);   // newest first
        DataContext = item;
        if (_items.Count < 2) return;
        HeaderText.Text = Loc.F("NotifyCompleteMany", _items.Count);
        SingleInfo.Visibility = OpenButton.Visibility = FolderButton.Visibility = Visibility.Collapsed;
        ListBorder.Visibility = Visibility.Visible;
        OpenButton.IsDefault = false;
    }

    void Open_Click(object sender, RoutedEventArgs e)
    {
        Shell.OpenFile(_items[0].FullPath);
        Close();
    }

    void Folder_Click(object sender, RoutedEventArgs e)
    {
        Shell.ShowInFolder(_items[0].FullPath, _items[0].SaveFolder);
        Close();
    }

    static DownloadItem? ItemOf(object sender) => (sender as FrameworkElement)?.DataContext as DownloadItem;

    void RowOpen_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } i) Shell.OpenFile(i.FullPath);
    }

    void RowFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } i) Shell.ShowInFolder(i.FullPath, i.SaveFolder);
    }

    void Close_Click(object sender, RoutedEventArgs e) => Close();
}
