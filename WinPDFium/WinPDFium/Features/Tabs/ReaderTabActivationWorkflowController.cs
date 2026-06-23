using System;

namespace WinPDFium;

internal sealed record ReaderTabActivationWorkflowContext(
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<bool> IsDarkTheme,
    Func<string> GetSidebarTab);

internal sealed record ReaderTabActivationWorkflowProviders(
    Func<ReaderTabLifecycleController> GetTabLifecycleController,
    Func<ReaderTabActivationController> GetTabActivationController,
    Func<ReaderWorkCancellationController> GetWorkCancellationController);

internal sealed record ReaderTabActivationWorkflowActions(
    Action<PdfDocumentTabViewModel> SetActiveTab,
    Action<PdfDocumentTabViewModel> ReleaseInactiveTabResources);

internal sealed class ReaderTabActivationWorkflowController
{
    private readonly ReaderTabActivationWorkflowContext _context;
    private readonly ReaderTabActivationWorkflowProviders _providers;
    private readonly ReaderTabActivationWorkflowActions _actions;
    private readonly ReaderTabScrollPositionController _tabScrollPositionController;

    public ReaderTabActivationWorkflowController(
        ReaderTabActivationWorkflowContext context,
        ReaderTabActivationWorkflowProviders providers,
        ReaderTabActivationWorkflowActions actions,
        ReaderTabScrollPositionController tabScrollPositionController)
    {
        _context = context;
        _providers = providers;
        _actions = actions;
        _tabScrollPositionController = tabScrollPositionController;
    }

    public void ActivateTab(PdfDocumentTabViewModel tab)
    {
        ReaderTabLifecycleController tabLifecycleController = _providers.GetTabLifecycleController();
        PdfDocumentTabViewModel activeTab = _context.GetActiveTab();
        tabLifecycleController.PrepareActivation(tab);

        if (!ReferenceEquals(tab, activeTab))
        {
            CaptureActiveTabScrollPosition();
        }

        tab.SetTheme(_context.IsDarkTheme());
        _providers.GetWorkCancellationController().CancelAll();
        if (!ReferenceEquals(tab, activeTab))
        {
            _actions.ReleaseInactiveTabResources(activeTab);
        }

        _actions.SetActiveTab(tab);
        tabLifecycleController.ApplyActiveFlags(tab);
        _providers.GetTabActivationController().ApplyActivation(tab, _context.GetSidebarTab());
    }

    public void CaptureActiveTabScrollPosition()
    {
        _tabScrollPositionController.Capture(_context.GetActiveTab());
    }

    public void RestoreActiveTabScrollPosition()
    {
        _tabScrollPositionController.RestoreActiveTab(_context.GetActiveTab());
    }

    public void RestoreLoadedDocumentPosition()
    {
        _tabScrollPositionController.RestoreLoadedDocument(_context.GetActiveTab());
    }
}
