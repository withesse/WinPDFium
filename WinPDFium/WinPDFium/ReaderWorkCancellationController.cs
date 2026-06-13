using System;
using System.Threading;

namespace WinPDFium;

internal sealed record ReaderWorkCancellationContext(
    Func<CancellationTokenSource?> GetDocumentBackgroundCancellation);

internal sealed record ReaderWorkCancellationActions(
    Action<CancellationTokenSource?> SetDocumentBackgroundCancellation);

internal sealed class ReaderWorkCancellationController
{
    private readonly PageRenderController _pageRenderController;
    private readonly ThumbnailRenderController _thumbnailRenderController;
    private readonly SearchSessionController _searchSessionController;
    private readonly ReaderWorkCancellationContext _context;
    private readonly ReaderWorkCancellationActions _actions;

    public ReaderWorkCancellationController(
        PageRenderController pageRenderController,
        ThumbnailRenderController thumbnailRenderController,
        SearchSessionController searchSessionController,
        ReaderWorkCancellationContext context,
        ReaderWorkCancellationActions actions)
    {
        _pageRenderController = pageRenderController;
        _thumbnailRenderController = thumbnailRenderController;
        _searchSessionController = searchSessionController;
        _context = context;
        _actions = actions;
    }

    public void CancelAll()
    {
        CancelCurrentRender();
        _thumbnailRenderController.Cancel();

        CancelDocumentBackgroundWork();

        _searchSessionController.Cancel();
    }

    public CancellationToken CreateDocumentBackgroundToken()
    {
        CancelDocumentBackgroundWork();

        var documentBackgroundCancellation = new CancellationTokenSource();
        _actions.SetDocumentBackgroundCancellation(documentBackgroundCancellation);
        return documentBackgroundCancellation.Token;
    }

    public void CancelCurrentRender()
    {
        _pageRenderController.Cancel();
    }

    private void CancelDocumentBackgroundWork()
    {
        CancellationTokenSource? documentBackgroundCancellation = _context.GetDocumentBackgroundCancellation();
        documentBackgroundCancellation?.Cancel();
        documentBackgroundCancellation?.Dispose();
        _actions.SetDocumentBackgroundCancellation(null);
    }
}
