namespace WinPDFium;

internal sealed class ReaderRenderingStateController
{
    private readonly ReaderToolbarSurfaceController _toolbarSurfaceController;

    public ReaderRenderingStateController(ReaderToolbarSurfaceController toolbarSurfaceController)
    {
        _toolbarSurfaceController = toolbarSurfaceController;
    }

    public void Apply(bool isRendering, bool isLoadingDocument)
    {
        _toolbarSurfaceController.ApplyRenderingState(isRendering || isLoadingDocument);
    }
}
