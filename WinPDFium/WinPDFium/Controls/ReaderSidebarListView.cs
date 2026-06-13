using Microsoft.UI.Xaml.Controls;

namespace WinPDFium.Controls;

public sealed class ReaderSidebarListView : ListView
{
    public ReaderSidebarListView()
    {
        IsItemClickEnabled = true;
        SelectionMode = ListViewSelectionMode.None;
        ScrollViewer.SetHorizontalScrollBarVisibility(this, ScrollBarVisibility.Hidden);
        ScrollViewer.SetVerticalScrollBarVisibility(this, ScrollBarVisibility.Hidden);
    }
}
