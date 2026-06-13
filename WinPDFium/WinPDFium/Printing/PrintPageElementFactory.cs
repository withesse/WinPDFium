using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Imaging;
using WinPDFium.Pdf;

namespace WinPDFium.Printing;

internal sealed class PrintPageElementFactory
{
    private readonly PrintPageLayoutPlanner _layoutPlanner;
    private readonly ReaderPrintOptions _printOptions;

    public PrintPageElementFactory(
        PrintPageLayoutPlanner layoutPlanner,
        ReaderPrintOptions printOptions)
    {
        _layoutPlanner = layoutPlanner;
        _printOptions = printOptions;
    }

    public async Task<UIElement> CreateAsync(
        PdfDocumentTabViewModel tab,
        int pageIndex,
        bool isTabAvailable)
    {
        if (!isTabAvailable ||
            tab.Engine is null ||
            pageIndex < 0 ||
            pageIndex >= tab.Pages.Count)
        {
            throw new InvalidOperationException("打印文档已不可用。");
        }

        PdfPageViewModel page = tab.Pages[pageIndex];
        PrintPageLayout layout = _layoutPlanner.CreateLayout(
            page.WidthPoints,
            page.HeightPoints,
            tab.RotationDegrees,
            _printOptions.RenderZoom);
        PdfRenderResult result = await tab.Engine.RenderPageAsync(
            pageIndex,
            layout.RenderZoom,
            rotationDegrees: layout.RotationDegrees,
            cancellationToken: CancellationToken.None);
        var bitmap = await PdfBitmapFactory.CreateAsync(result.Pixels);

        var surface = new Grid
        {
            Width = layout.Width,
            Height = layout.Height,
            Background = new SolidColorBrush(Colors.White)
        };
        surface.Children.Add(new Image
        {
            Source = bitmap,
            Width = layout.Width,
            Height = layout.Height,
            Stretch = Stretch.Fill
        });
        PrintAnnotationRenderer.AddAnnotations(surface, page, layout.Width, layout.Height);

        return new Border
        {
            Width = layout.Width,
            Height = layout.Height,
            Background = new SolidColorBrush(Colors.White),
            Child = surface
        };
    }
}
