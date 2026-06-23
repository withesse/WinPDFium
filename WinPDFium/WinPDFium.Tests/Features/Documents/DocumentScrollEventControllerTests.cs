using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;
using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentScrollEventControllerTests
{
    [Fact]
    public async Task HandleViewChangedAsync_RendersVisiblePageBeforeStartingThumbnails()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(0));
        tab.Pages.Add(CreatePage(1));

        var events = new List<string>();
        var visiblePages = new VisiblePageWindowController(
            ReaderPageLayoutOptions.Default,
            () => tab.Pages,
            () => 0,
            static (_, _) => { },
            () => PageViewMode.Continuous);

        var controller = new DocumentScrollEventController(
            new DocumentScrollEventSurfaces(GetScrollSurface: () => null),
            visiblePages,
            new DocumentScrollEventActions(
                UpdateOverlayScrollbar: () => events.Add("scrollbar"),
                SetPageIndex: pageIndex => events.Add($"page:{pageIndex}"),
                UpdateDocumentUi: () => events.Add("ui"),
                CancelCurrentRender: () => events.Add("cancel"),
                ApplyMemoryPressurePolicy: (_, _, previous, current) =>
                {
                    events.Add(previous is null
                        ? $"memory:null->{current.First}-{current.Last}"
                        : $"memory:{previous.Value.First}-{previous.Value.Last}->{current.First}-{current.Last}");
                    return NormalPressure();
                },
                StartThumbnailRendering: () => events.Add("thumbnails"),
                RenderPagesAroundAsync: (pageIndex, currentPageOnly, previewOnly) =>
                {
                    events.Add($"render:{pageIndex}:{currentPageOnly}:{previewOnly}");
                    MarkPageRendered(tab, pageIndex);
                    return Task.CompletedTask;
                }));

        await controller.HandleViewChangedAsync(
            tab,
            currentPageIndex: 1,
            isUpdatingFromScroll: false,
            isIntermediate: false);

        Assert.Equal(new[] { "scrollbar", "page:0", "memory:null->0-1", "ui", "cancel" }, events);

        await Task.Delay(250);

        Assert.Equal(
            new[]
            {
                "scrollbar",
                "page:0",
                "memory:null->0-1",
                "ui",
                "cancel",
                "render:0:False:True",   // Phase 1: instant preview paint
                "render:0:False:False",  // Phase 2: full-resolution upgrade
                "memory:null->0-1",
                "render:1:True:True",
                "memory:null->0-1",
                "thumbnails"
            },
            events);
    }

    [Fact]
    public async Task HandleViewChangedAsync_DebouncesRepeatedScrollRenders()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(0));
        tab.Pages.Add(CreatePage(1));

        var events = new List<string>();
        var visiblePages = new VisiblePageWindowController(
            ReaderPageLayoutOptions.Default,
            () => tab.Pages,
            () => 0,
            static (_, _) => { },
            () => PageViewMode.Continuous);

        var controller = new DocumentScrollEventController(
            new DocumentScrollEventSurfaces(GetScrollSurface: () => null),
            visiblePages,
            new DocumentScrollEventActions(
                UpdateOverlayScrollbar: () => events.Add("scrollbar"),
                SetPageIndex: pageIndex => events.Add($"page:{pageIndex}"),
                UpdateDocumentUi: () => events.Add("ui"),
                CancelCurrentRender: () => events.Add("cancel"),
                ApplyMemoryPressurePolicy: (_, _, previous, current) =>
                {
                    events.Add(previous is null
                        ? $"memory:null->{current.First}-{current.Last}"
                        : $"memory:{previous.Value.First}-{previous.Value.Last}->{current.First}-{current.Last}");
                    return NormalPressure();
                },
                StartThumbnailRendering: () => events.Add("thumbnails"),
                RenderPagesAroundAsync: (pageIndex, _, _) =>
                {
                    events.Add($"render:{pageIndex}");
                    MarkPageRendered(tab, pageIndex);
                    return Task.CompletedTask;
                }));

        await controller.HandleViewChangedAsync(
            tab,
            currentPageIndex: 1,
            isUpdatingFromScroll: false,
            isIntermediate: false);
        await controller.HandleViewChangedAsync(
            tab,
            currentPageIndex: 1,
            isUpdatingFromScroll: false,
            isIntermediate: false);

        await Task.Delay(250);

        // The first scroll's deferred render is debounced away; the second renders page 0 twice —
        // the instant preview pass and the full-resolution upgrade.
        Assert.Equal(2, events.Count(item => item == "render:0"));
        Assert.Equal(3, events.Count(item => item.StartsWith("memory:", System.StringComparison.Ordinal)));
    }

    [Fact]
    public async Task HandleViewChangedAsync_UsesPreviewRenderWhenMemoryPressureIsElevated()
    {
        var tab = new PdfDocumentTabViewModel();
        tab.Pages.Add(CreatePage(0));
        tab.Pages.Add(CreatePage(1));

        var events = new List<string>();
        var visiblePages = new VisiblePageWindowController(
            ReaderPageLayoutOptions.Default,
            () => tab.Pages,
            () => 0,
            static (_, _) => { },
            () => PageViewMode.Continuous);

        var controller = new DocumentScrollEventController(
            new DocumentScrollEventSurfaces(GetScrollSurface: () => null),
            visiblePages,
            new DocumentScrollEventActions(
                UpdateOverlayScrollbar: () => events.Add("scrollbar"),
                SetPageIndex: pageIndex => events.Add($"page:{pageIndex}"),
                UpdateDocumentUi: () => events.Add("ui"),
                CancelCurrentRender: () => events.Add("cancel"),
                ApplyMemoryPressurePolicy: (_, _, _, _) => ElevatedPressure(),
                StartThumbnailRendering: () => events.Add("thumbnails"),
                RenderPagesAroundAsync: (pageIndex, currentPageOnly, previewOnly) =>
                {
                    events.Add($"render:{pageIndex}:{currentPageOnly}:{previewOnly}");
                    MarkPageRendered(tab, pageIndex);
                    return Task.CompletedTask;
                }));

        await controller.HandleViewChangedAsync(
            tab,
            currentPageIndex: 1,
            isUpdatingFromScroll: false,
            isIntermediate: false);

        await Task.Delay(250);

        Assert.Contains("render:0:False:True", events);
    }

    [Fact]
    public async Task HandleViewChangedAsync_DoesNotDebounceMemoryAcrossDifferentTabs()
    {
        var firstTab = new PdfDocumentTabViewModel();
        firstTab.Pages.Add(CreatePage(0));
        firstTab.Pages.Add(CreatePage(1));

        var secondTab = new PdfDocumentTabViewModel();
        secondTab.Pages.Add(CreatePage(0));
        secondTab.Pages.Add(CreatePage(1));

        PdfDocumentTabViewModel activeTab = firstTab;
        var events = new List<string>();
        var visiblePages = new VisiblePageWindowController(
            ReaderPageLayoutOptions.Default,
            () => activeTab.Pages,
            () => 0,
            static (_, _) => { },
            () => PageViewMode.Continuous);

        var controller = new DocumentScrollEventController(
            new DocumentScrollEventSurfaces(GetScrollSurface: () => null),
            visiblePages,
            new DocumentScrollEventActions(
                UpdateOverlayScrollbar: () => events.Add("scrollbar"),
                SetPageIndex: pageIndex => events.Add($"page:{pageIndex}"),
                UpdateDocumentUi: () => events.Add("ui"),
                CancelCurrentRender: () => events.Add("cancel"),
                ApplyMemoryPressurePolicy: (tab, _, _, _) =>
                {
                    events.Add(ReferenceEquals(tab, firstTab) ? "memory:first" : "memory:second");
                    return NormalPressure();
                },
                StartThumbnailRendering: () => events.Add("thumbnails"),
                RenderPagesAroundAsync: (pageIndex, _, _) =>
                {
                    events.Add($"render:{pageIndex}");
                    MarkPageRendered(activeTab, pageIndex);
                    return Task.CompletedTask;
                }));

        await controller.HandleViewChangedAsync(
            firstTab,
            currentPageIndex: 0,
            isUpdatingFromScroll: false,
            isIntermediate: true);

        activeTab = secondTab;
        await controller.HandleViewChangedAsync(
            secondTab,
            currentPageIndex: 0,
            isUpdatingFromScroll: false,
            isIntermediate: true);

        Assert.Contains("memory:first", events);
        Assert.Contains("memory:second", events);
    }

    private static PdfPageViewModel CreatePage(int pageIndex)
    {
        var page = new PdfPageViewModel(pageIndex, widthPoints: 72, heightPoints: 72);
        page.UpdateDisplaySize(zoom: 1, rotationDegrees: 0);
        return page;
    }

    private static void MarkPageRendered(PdfDocumentTabViewModel tab, int pageIndex)
    {
        if (pageIndex < 0 || pageIndex >= tab.Pages.Count)
        {
            return;
        }

        // Idempotent: a page that already has a visual stays as-is. (Also avoids re-assigning the
        // uninitialized BitmapImage marker, whose Equals would throw on the second set.)
        if (tab.Pages[pageIndex].Thumbnail is not null)
        {
            return;
        }

        tab.Pages[pageIndex].Thumbnail = CreateThumbnailMarker();
    }

    private static BitmapImage CreateThumbnailMarker()
    {
        return (BitmapImage)RuntimeHelpers.GetUninitializedObject(typeof(BitmapImage));
    }

    private static PdfMemoryPressureSnapshot NormalPressure()
    {
        return new PdfMemoryPressureSnapshot(
            PdfMemoryPressureLevel.Normal,
            PrivateBytes: 0,
            HeapBytes: 0,
            BitmapCacheBytes: 0);
    }

    private static PdfMemoryPressureSnapshot ElevatedPressure()
    {
        return new PdfMemoryPressureSnapshot(
            PdfMemoryPressureLevel.Elevated,
            PrivateBytes: 0,
            HeapBytes: 0,
            BitmapCacheBytes: 0);
    }
}
