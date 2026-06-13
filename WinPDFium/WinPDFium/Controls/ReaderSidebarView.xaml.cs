using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium.Controls;

public sealed partial class ReaderSidebarView : UserControl
{
    public ReaderSidebarView()
    {
        InitializeComponent();
        SidebarScrollbarElement.TrackPointerEntered += (_, e) => ScrollTrackPointerEntered?.Invoke(this, e);
        SidebarScrollbarElement.TrackPointerExited += (_, e) => ScrollTrackPointerExited?.Invoke(this, e);
        SidebarScrollbarElement.TrackPointerPressed += (_, e) => ScrollTrackPointerPressed?.Invoke(this, e);
        SidebarScrollbarElement.ThumbPointerCanceled += (_, e) => ScrollThumbPointerCanceled?.Invoke(this, e);
        SidebarScrollbarElement.ThumbPointerCaptureLost += (_, e) => ScrollThumbPointerCaptureLost?.Invoke(this, e);
        SidebarScrollbarElement.ThumbPointerMoved += (_, e) => ScrollThumbPointerMoved?.Invoke(this, e);
        SidebarScrollbarElement.ThumbPointerPressed += (_, e) => ScrollThumbPointerPressed?.Invoke(this, e);
        SidebarScrollbarElement.ThumbPointerReleased += (_, e) => ScrollThumbPointerReleased?.Invoke(this, e);
    }

    public event ItemClickEventHandler? SidebarItemClick;

    public event RoutedEventHandler? SidebarListLoaded;

    public event SizeChangedEventHandler? SidebarListHostSizeChanged;

    public event SizeChangedEventHandler? SidebarListSizeChanged;

    public event PointerEventHandler? ScrollTrackPointerEntered;

    public event PointerEventHandler? ScrollTrackPointerExited;

    public event PointerEventHandler? ScrollTrackPointerPressed;

    public event PointerEventHandler? ScrollThumbPointerCanceled;

    public event PointerEventHandler? ScrollThumbPointerCaptureLost;

    public event PointerEventHandler? ScrollThumbPointerMoved;

    public event PointerEventHandler? ScrollThumbPointerPressed;

    public event PointerEventHandler? ScrollThumbPointerReleased;

    public Button ThumbnailsTabButton => ThumbnailsTabButtonElement;

    public Button OutlineTabButton => OutlineTabButtonElement;

    public Button BookmarksTabButton => BookmarksTabButtonElement;

    public TextBlock SidebarTitle => SidebarTitleElement;

    public Grid SidebarListHostGrid => SidebarListHostGridElement;

    public ListView ThumbnailListView => ThumbnailListViewElement;

    public ListView OutlineListView => OutlineListViewElement;

    public ListView BookmarkListView => BookmarkListViewElement;

    public StackPanel BookmarkEmptyText => BookmarkEmptyTextElement;

    public Grid SidebarScrollTrack => SidebarScrollbarElement.Track;

    public Border SidebarScrollThumb => SidebarScrollbarElement.Thumb;

    private void SidebarListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        SidebarItemClick?.Invoke(this, e);
    }

    private void SidebarListView_Loaded(object sender, RoutedEventArgs e)
    {
        SidebarListLoaded?.Invoke(this, e);
    }

    private void SidebarListHostGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        SidebarListHostSizeChanged?.Invoke(this, e);
    }

    private void SidebarListView_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        SidebarListSizeChanged?.Invoke(this, e);
    }

}
