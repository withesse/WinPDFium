using System.Collections.Generic;
using System.Threading.Tasks;
using WinPDFium.Core;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderPageRenderWorkflowControllerTests
{
    [Fact]
    public async Task RenderPagesAroundAsync_CancelsThumbnailsBeforePageRenderAndRestoresThemAfter()
    {
        var events = new List<string>();
        var activeTab = new PdfDocumentTabViewModel();
        using var pageRenderController = new PageRenderController(
            PdfRenderOptions.Default,
            new PdfPageWorkPlanner(),
            ReaderPageLayoutOptions.Default,
            new PageRenderSessionContext(
                IsDocumentSessionAlive: (_, _) => true),
            new PageRenderViewportContext(
                GetViewportTop: () => 0,
                GetViewportHeight: () => 0,
                GetPageBoundaryOffset: _ => 0),
            new PageRenderActions(
                ApplyMemoryPressurePolicy: (_, _) => default,
                GetColorMode: () => PageColorMode.Normal));
        var controller = new ReaderPageRenderWorkflowController(
            pageRenderController,
            new ReaderPageRenderWorkflowContext(
                GetActiveTab: () => activeTab,
                GetRenderDpi: () => 96),
            new ReaderPageRenderWorkflowActions(
                SetRenderingState: _ => events.Add("set-rendering"),
                UpdateCommandState: () => events.Add("update-command"),
                CancelThumbnailRendering: () => events.Add("cancel-thumbnails"),
                FlushDeferredThumbnailRendering: () =>
                {
                    events.Add("flush-thumbnails");
                    return false;
                },
                RenderVisibleThumbnailsWhenReady: () => events.Add("render-visible-thumbnails"),
                ShowErrorAsync: (_, _) => Task.CompletedTask));

        await controller.RenderPagesAroundAsync(0);

        Assert.Equal(
            new[]
            {
                "cancel-thumbnails",
                "flush-thumbnails",
                "render-visible-thumbnails"
            },
            events);
    }

    [Fact]
    public async Task RenderPagesAroundAsync_DoesNotRestartVisibleThumbnailsWhenDeferredRequestFlushes()
    {
        var events = new List<string>();
        var activeTab = new PdfDocumentTabViewModel();
        using var pageRenderController = new PageRenderController(
            PdfRenderOptions.Default,
            new PdfPageWorkPlanner(),
            ReaderPageLayoutOptions.Default,
            new PageRenderSessionContext(
                IsDocumentSessionAlive: (_, _) => true),
            new PageRenderViewportContext(
                GetViewportTop: () => 0,
                GetViewportHeight: () => 0,
                GetPageBoundaryOffset: _ => 0),
            new PageRenderActions(
                ApplyMemoryPressurePolicy: (_, _) => default,
                GetColorMode: () => PageColorMode.Normal));
        var controller = new ReaderPageRenderWorkflowController(
            pageRenderController,
            new ReaderPageRenderWorkflowContext(
                GetActiveTab: () => activeTab,
                GetRenderDpi: () => 96),
            new ReaderPageRenderWorkflowActions(
                SetRenderingState: _ => { },
                UpdateCommandState: () => { },
                CancelThumbnailRendering: () => events.Add("cancel-thumbnails"),
                FlushDeferredThumbnailRendering: () =>
                {
                    events.Add("flush-thumbnails");
                    return true;
                },
                RenderVisibleThumbnailsWhenReady: () => events.Add("render-visible-thumbnails"),
                ShowErrorAsync: (_, _) => Task.CompletedTask));

        await controller.RenderPagesAroundAsync(0);

        Assert.Equal(
            new[]
            {
                "cancel-thumbnails",
                "flush-thumbnails"
            },
            events);
    }
}
