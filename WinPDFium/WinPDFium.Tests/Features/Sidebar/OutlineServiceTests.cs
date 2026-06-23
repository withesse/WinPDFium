using System.Collections.Generic;
using WinPDFium;
using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class OutlineServiceTests
{
    [Fact]
    public void CreateOutlineItems_UsesPdfOutlineWhenAvailable()
    {
        var service = new OutlineService();
        var outline = new List<PdfOutlineItem>
        {
            new("Chapter", 3, 1)
        };

        IReadOnlyList<ReaderSidebarEntry> items = service.CreateOutlineItems(outline, pageCount: 10);

        ReaderSidebarEntry item = Assert.Single(items);
        Assert.Equal("Chapter", item.Title);
        Assert.Equal(3, item.PageIndex);
        Assert.Equal(1, item.Level);
    }

    [Fact]
    public void CreateOutlineItems_FallsBackToPagesWhenOutlineEmpty()
    {
        var service = new OutlineService();

        IReadOnlyList<ReaderSidebarEntry> items = service.CreateOutlineItems([], pageCount: 3);

        Assert.Equal(3, items.Count);
        Assert.Equal("文档开始", items[0].Title);
        Assert.Equal(0, items[0].PageIndex);
        Assert.Equal("第 2 页", items[1].Title);
        Assert.Equal(1, items[1].PageIndex);
        Assert.Equal("第 3 页", items[2].Title);
        Assert.Equal(2, items[2].PageIndex);
    }

    [Fact]
    public void CreateOutlineItems_ReturnsEmptyWhenNoOutlineAndNoPages()
    {
        var service = new OutlineService();

        IReadOnlyList<ReaderSidebarEntry> items = service.CreateOutlineItems([], pageCount: 0);

        Assert.Empty(items);
    }
}
