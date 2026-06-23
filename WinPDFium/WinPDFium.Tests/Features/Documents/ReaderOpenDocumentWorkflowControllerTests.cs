using Microsoft.UI.Xaml.Media.Imaging;
using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderOpenDocumentWorkflowControllerTests
{
    [Fact]
    public void ShouldSkipOpenBackgroundPageEnhancement_ReturnsTrueForPreviewUnderMemoryPressure()
    {
        var tab = CreateTabWithCurrentPage();
        tab.Pages[0].MarkRendered((WriteableBitmap)null!, PdfPageRenderQuality.Preview);
        var pressure = new PdfMemoryPressureSnapshot(
            PdfMemoryPressureLevel.Elevated,
            PrivateBytes: 0,
            HeapBytes: 0,
            BitmapCacheBytes: 0);

        bool shouldSkip = ReaderOpenDocumentWorkflowController.ShouldSkipOpenBackgroundPageEnhancement(tab, pressure);

        Assert.True(shouldSkip);
    }

    [Fact]
    public void ShouldSkipOpenBackgroundPageEnhancement_ReturnsFalseForPreviewWithoutMemoryPressure()
    {
        var tab = CreateTabWithCurrentPage();
        tab.Pages[0].MarkRendered((WriteableBitmap)null!, PdfPageRenderQuality.Preview);
        var pressure = new PdfMemoryPressureSnapshot(
            PdfMemoryPressureLevel.Normal,
            PrivateBytes: 0,
            HeapBytes: 0,
            BitmapCacheBytes: 0);

        bool shouldSkip = ReaderOpenDocumentWorkflowController.ShouldSkipOpenBackgroundPageEnhancement(tab, pressure);

        Assert.False(shouldSkip);
    }

    [Fact]
    public void ShouldSkipOpenBackgroundPageEnhancement_ReturnsFalseForThumbnailOnlyPage()
    {
        var tab = CreateTabWithCurrentPage();
        tab.Pages[0].Thumbnail = (BitmapImage)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(
            typeof(BitmapImage));
        var pressure = new PdfMemoryPressureSnapshot(
            PdfMemoryPressureLevel.Elevated,
            PrivateBytes: 0,
            HeapBytes: 0,
            BitmapCacheBytes: 0);

        bool shouldSkip = ReaderOpenDocumentWorkflowController.ShouldSkipOpenBackgroundPageEnhancement(tab, pressure);

        Assert.False(shouldSkip);
    }

    private static PdfDocumentTabViewModel CreateTabWithCurrentPage()
    {
        var tab = new PdfDocumentTabViewModel();
        var page = new PdfPageViewModel(pageIndex: 0, widthPoints: 72, heightPoints: 72);
        page.UpdateDisplaySize(zoom: 1, rotationDegrees: 0);
        tab.Pages.Add(page);
        tab.PageIndex = 0;
        return tab;
    }
}
