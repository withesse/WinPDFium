using Xunit;

namespace WinPDFium.Tests;

public sealed class SidebarStateServiceTests
{
    [Theory]
    [InlineData("Thumbnails", SidebarTab.Thumbnails, "缩略图", true, false, false, false)]
    [InlineData("Outline", SidebarTab.Outline, "目录", false, true, false, false)]
    [InlineData("Bookmarks", SidebarTab.Bookmarks, "书签", false, false, true, true)]
    [InlineData("Unknown", SidebarTab.Thumbnails, "缩略图", true, false, false, false)]
    [InlineData(null, SidebarTab.Thumbnails, "缩略图", true, false, false, false)]
    public void CreateState_ReturnsExpectedSidebarState(
        string? tab,
        SidebarTab expectedActiveTab,
        string expectedTitle,
        bool showThumbnails,
        bool showOutline,
        bool showBookmarks,
        bool showBookmarkEmptyText)
    {
        var service = new SidebarStateService();

        SidebarState state = service.CreateState(tab);

        Assert.Equal(expectedActiveTab, state.ActiveTab);
        Assert.Equal(expectedTitle, state.Title);
        Assert.Equal(showThumbnails, state.ShowThumbnails);
        Assert.Equal(showOutline, state.ShowOutline);
        Assert.Equal(showBookmarks, state.ShowBookmarks);
        Assert.Equal(showBookmarkEmptyText, state.ShowBookmarkEmptyText);
    }

    [Theory]
    [InlineData(SidebarRefreshTrigger.None, false, false, false, false)]
    [InlineData(SidebarRefreshTrigger.ListLoaded, true, false, true, true)]
    [InlineData(SidebarRefreshTrigger.SizeChanged, true, true, false, true)]
    public void CreateRefreshPlan_ReturnsExpectedRefreshSteps(
        SidebarRefreshTrigger trigger,
        bool hookNow,
        bool updateNow,
        bool hookDeferred,
        bool updateDeferred)
    {
        var service = new SidebarStateService();

        SidebarRefreshPlan plan = service.CreateRefreshPlan(trigger);

        Assert.Equal(hookNow, plan.HookNow);
        Assert.Equal(updateNow, plan.UpdateNow);
        Assert.Equal(hookDeferred, plan.HookDeferred);
        Assert.Equal(updateDeferred, plan.UpdateDeferred);
    }

    [Theory]
    [InlineData(SidebarTab.Thumbnails, "Thumbnails")]
    [InlineData(SidebarTab.Outline, "Outline")]
    [InlineData(SidebarTab.Bookmarks, "Bookmarks")]
    public void ToTabKey_ReturnsPersistedTabKey(
        SidebarTab tab,
        string expected)
    {
        Assert.Equal(expected, SidebarStateService.ToTabKey(tab));
    }
}
