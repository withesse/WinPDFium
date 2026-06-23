namespace WinPDFium;

public sealed class SidebarStateService
{
    public SidebarRefreshPlan CreateRefreshPlan(SidebarRefreshTrigger trigger)
    {
        return trigger switch
        {
            SidebarRefreshTrigger.ListLoaded => new SidebarRefreshPlan(
                HookNow: true,
                UpdateNow: false,
                HookDeferred: true,
                UpdateDeferred: true),
            SidebarRefreshTrigger.SizeChanged => new SidebarRefreshPlan(
                HookNow: true,
                UpdateNow: true,
                HookDeferred: false,
                UpdateDeferred: true),
            _ => new SidebarRefreshPlan(false, false, false, false)
        };
    }

    public SidebarState CreateState(string? tab)
    {
        SidebarTab normalized = NormalizeTab(tab);
        return new SidebarState(
            normalized,
            Title: normalized switch
            {
                SidebarTab.Outline => "目录",
                SidebarTab.Bookmarks => "书签",
                _ => "缩略图"
            },
            ShowThumbnails: normalized == SidebarTab.Thumbnails,
            ShowOutline: normalized == SidebarTab.Outline,
            ShowBookmarks: normalized == SidebarTab.Bookmarks,
            ShowBookmarkEmptyText: normalized == SidebarTab.Bookmarks);
    }

    public static SidebarTab NormalizeTab(string? tab)
    {
        return tab switch
        {
            SidebarTabKeys.Outline => SidebarTab.Outline,
            SidebarTabKeys.Bookmarks => SidebarTab.Bookmarks,
            _ => SidebarTab.Thumbnails
        };
    }

    public static string ToTabKey(SidebarTab tab)
    {
        return tab switch
        {
            SidebarTab.Outline => SidebarTabKeys.Outline,
            SidebarTab.Bookmarks => SidebarTabKeys.Bookmarks,
            _ => SidebarTabKeys.Thumbnails
        };
    }
}

public enum SidebarTab
{
    Thumbnails,
    Outline,
    Bookmarks
}

public readonly record struct SidebarState(
    SidebarTab ActiveTab,
    string Title,
    bool ShowThumbnails,
    bool ShowOutline,
    bool ShowBookmarks,
    bool ShowBookmarkEmptyText);

public enum SidebarRefreshTrigger
{
    None,
    ListLoaded,
    SizeChanged
}

public readonly record struct SidebarRefreshPlan(
    bool HookNow,
    bool UpdateNow,
    bool HookDeferred,
    bool UpdateDeferred);
