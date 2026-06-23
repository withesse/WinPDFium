using System;

namespace WinPDFium;

internal sealed record ReaderOverlayScrollbarContext(
    Func<string> GetSidebarTab);

internal sealed record ReaderOverlayScrollbarSurfaces(
    Func<ReaderOverlayScrollbarEventController?> GetOverlayScrollbarEventController,
    Func<ReaderDocumentSurfaceController?> GetDocumentSurfaceController,
    Func<ReaderSidebarSurfaceController?> GetSidebarSurfaceController,
    Func<ReaderSidebarScrollViewerController?> GetSidebarScrollViewerController);

internal sealed class ReaderOverlayScrollbarWorkflowController
{
    private readonly ReaderRefreshPlanController _refreshPlanController;
    private readonly ReaderOverlayScrollbarContext _context;
    private readonly ReaderOverlayScrollbarSurfaces _surfaces;

    public ReaderOverlayScrollbarWorkflowController(
        ReaderRefreshPlanController refreshPlanController,
        ReaderOverlayScrollbarContext context,
        ReaderOverlayScrollbarSurfaces surfaces)
    {
        _refreshPlanController = refreshPlanController;
        _context = context;
        _surfaces = surfaces;
    }

    public void HookActiveSidebarScrollViewer()
    {
        _surfaces.GetSidebarScrollViewerController()?.HookActiveScrollViewer(_context.GetSidebarTab());
    }

    public void UpdateSidebarScrollbar()
    {
        _surfaces.GetOverlayScrollbarEventController()?.UpdateSidebarScrollbar();
    }

    public void UpdateDocumentScrollbar()
    {
        _surfaces.GetOverlayScrollbarEventController()?.UpdateDocumentScrollbar();
    }

    public double GetSidebarScrollTrackHeight()
    {
        return _surfaces.GetSidebarSurfaceController()?.GetScrollTrackHeight(_context.GetSidebarTab()) ?? 0;
    }

    public double GetDocumentScrollTrackHeight()
    {
        return _surfaces.GetDocumentSurfaceController()?.GetOverlayScrollTrackHeight() ?? 0;
    }

    public void ApplyOverlayScrollbarRefreshPlan(OverlayScrollbarRefreshPlan plan)
    {
        _refreshPlanController.ApplyOverlayScrollbarRefreshPlan(plan, UpdateDocumentScrollbar);
    }
}
