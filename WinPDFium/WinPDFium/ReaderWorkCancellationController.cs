using System;
using System.Threading;

namespace WinPDFium;

internal sealed class ReaderWorkCancellationController
{
    private readonly PageRenderController _pageRenderController;
    private readonly ThumbnailRenderController _thumbnailRenderController;
    private readonly SearchSessionController _searchSessionController;
    private readonly Func<CancellationTokenSource?> _getDocumentBackgroundCancellation;
    private readonly Action<CancellationTokenSource?> _setDocumentBackgroundCancellation;

    public ReaderWorkCancellationController(
        PageRenderController pageRenderController,
        ThumbnailRenderController thumbnailRenderController,
        SearchSessionController searchSessionController,
        Func<CancellationTokenSource?> getDocumentBackgroundCancellation,
        Action<CancellationTokenSource?> setDocumentBackgroundCancellation)
    {
        _pageRenderController = pageRenderController;
        _thumbnailRenderController = thumbnailRenderController;
        _searchSessionController = searchSessionController;
        _getDocumentBackgroundCancellation = getDocumentBackgroundCancellation;
        _setDocumentBackgroundCancellation = setDocumentBackgroundCancellation;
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
        _setDocumentBackgroundCancellation(documentBackgroundCancellation);
        return documentBackgroundCancellation.Token;
    }

    public void CancelCurrentRender()
    {
        _pageRenderController.Cancel();
    }

    private void CancelDocumentBackgroundWork()
    {
        CancellationTokenSource? documentBackgroundCancellation = _getDocumentBackgroundCancellation();
        documentBackgroundCancellation?.Cancel();
        documentBackgroundCancellation?.Dispose();
        _setDocumentBackgroundCancellation(null);
    }
}
