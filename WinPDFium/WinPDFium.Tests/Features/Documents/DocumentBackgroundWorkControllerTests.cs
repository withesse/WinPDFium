using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Pdf;
using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentBackgroundWorkControllerTests
{
    [Fact]
    public async Task Start_DefersThumbnailsAndOutlineBeforeDelayedFirstPageEnhancement()
    {
        var controller = new DocumentBackgroundWorkController(
            firstPageEnhanceDelayMilliseconds: 90,
            thumbnailBackgroundDelayMilliseconds: 10,
            outlineBackgroundDelayMilliseconds: 20);
        using var cancellation = new CancellationTokenSource();
        var events = new List<string>();
        object sync = new();
        void AddEvent(string name)
        {
            lock (sync)
            {
                events.Add(name);
            }
        }

        string[] SnapshotEvents()
        {
            lock (sync)
            {
                return events.ToArray();
            }
        }

        var request = new DocumentBackgroundWorkRequest(
            Tab: new PdfDocumentTabViewModel(),
            Engine: null!,
            FilePath: "sample.pdf",
            OpenMonitor: new PdfOpenPerformanceMonitor(),
            IsLinearized: false,
            CancellationToken: cancellation.Token);

        controller.Start(
            request,
            new DocumentBackgroundWorkActions(
                ShouldSkipPageEnhancement: (_, _) => false,
                RenderPagesAroundAsync: (_, _) =>
                {
                    AddEvent("render");
                    return Task.CompletedTask;
                },
                LoadPageSizesInBackgroundAsync: (_, _, _) =>
                {
                    AddEvent("page_sizes");
                    return Task.CompletedTask;
                },
                BuildOutlineItemsAsync: (_, _, _) =>
                {
                    AddEvent("outline");
                    return Task.CompletedTask;
                },
                LoadDocumentAnnotationsAsync: (_, _, _) =>
                {
                    AddEvent("annotations");
                    return Task.CompletedTask;
                },
                StartThumbnailRendering: _ =>
                {
                    AddEvent("thumbnails");
                }));

        await Task.Delay(TimeSpan.FromMilliseconds(50));
        Assert.Empty(SnapshotEvents());

        await Task.Delay(TimeSpan.FromMilliseconds(80));
        cancellation.Cancel();

        Assert.Equal(new[] { "render" }, SnapshotEvents());
    }

    [Fact]
    public async Task Start_SkipsFirstPageEnhancementWithoutStartingBackgroundThumbnails()
    {
        var controller = new DocumentBackgroundWorkController(
            firstPageEnhanceDelayMilliseconds: 30,
            thumbnailBackgroundDelayMilliseconds: 10,
            outlineBackgroundDelayMilliseconds: 1000);
        using var cancellation = new CancellationTokenSource();
        var events = new List<string>();
        object sync = new();
        void AddEvent(string name)
        {
            lock (sync)
            {
                events.Add(name);
            }
        }

        string[] SnapshotEvents()
        {
            lock (sync)
            {
                return events.ToArray();
            }
        }

        var request = new DocumentBackgroundWorkRequest(
            Tab: new PdfDocumentTabViewModel(),
            Engine: null!,
            FilePath: "sample.pdf",
            OpenMonitor: new PdfOpenPerformanceMonitor(),
            IsLinearized: false,
            CancellationToken: cancellation.Token);

        controller.Start(
            request,
            new DocumentBackgroundWorkActions(
                ShouldSkipPageEnhancement: (_, _) =>
                {
                    AddEvent("skip");
                    return true;
                },
                RenderPagesAroundAsync: (_, _) =>
                {
                    AddEvent("render");
                    return Task.CompletedTask;
                },
                LoadPageSizesInBackgroundAsync: (_, _, _) => Task.CompletedTask,
                BuildOutlineItemsAsync: (_, _, _) => Task.CompletedTask,
                LoadDocumentAnnotationsAsync: (_, _, _) => Task.CompletedTask,
                StartThumbnailRendering: _ =>
                {
                    AddEvent("thumbnails");
                }));

        await Task.Delay(TimeSpan.FromMilliseconds(80));
        cancellation.Cancel();

        Assert.Equal(new[] { "skip" }, SnapshotEvents());
    }

    [Fact]
    public void DefaultFirstPageEnhanceDelay_DefersStartupEnhancementPastInitialWindowReadySampling()
    {
        Assert.True(DocumentBackgroundWorkController.DefaultFirstPageEnhanceDelayMilliseconds >= 4500);
        Assert.False(DocumentBackgroundWorkController.EnableOpenBackgroundThumbnailRendering);
        Assert.True(DocumentBackgroundWorkController.DefaultOutlineBackgroundDelayMilliseconds >
            DocumentBackgroundWorkController.DefaultFirstPageEnhanceDelayMilliseconds);
    }
}
