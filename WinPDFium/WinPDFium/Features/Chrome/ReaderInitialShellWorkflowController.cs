using System;
using System.Collections.ObjectModel;

namespace WinPDFium;

internal sealed record ReaderInitialShellContext(
    ObservableCollection<PdfDocumentTabViewModel> Tabs,
    Func<PdfDocumentTabViewModel> GetActiveTab,
    Func<string?> GetActiveTool,
    Func<bool> GetIsDarkTheme);

internal sealed record ReaderInitialShellProviders(
    Func<ReaderChromeWorkflowController?> GetChromeWorkflowController,
    Func<ReaderTabCollectionBindingController?> GetTabCollectionBindingController,
    Func<ReaderPageSurfaceHandlerController?> GetPageSurfaceHandlerController);

internal sealed record ReaderInitialShellActions(
    Action<ObservableCollection<PdfDocumentTabViewModel>> BindDocumentTabsSource,
    Action<ReaderCommands> SetReaderCommands);

internal sealed class ReaderInitialShellWorkflowController
{
    private readonly ReaderInitialShellContext _context;
    private readonly ReaderInitialShellProviders _providers;
    private readonly ReaderInitialShellActions _actions;
    private readonly ReaderTabLifecycleController _tabLifecycleController;
    private readonly ReaderCommandWorkflowController _commandWorkflowController;
    private readonly ReaderKeyboardAcceleratorWorkflowController _keyboardAcceleratorWorkflowController;
    private readonly ReaderSidebarChromeController _sidebarChromeController;
    private readonly ReaderDocumentUiController _documentUiController;

    public ReaderInitialShellWorkflowController(
        ReaderInitialShellContext context,
        ReaderTabLifecycleController tabLifecycleController,
        ReaderCommandWorkflowController commandWorkflowController,
        ReaderKeyboardAcceleratorWorkflowController keyboardAcceleratorWorkflowController,
        ReaderSidebarChromeController sidebarChromeController,
        ReaderDocumentUiController documentUiController,
        ReaderInitialShellProviders providers,
        ReaderInitialShellActions actions)
    {
        _context = context;
        _tabLifecycleController = tabLifecycleController;
        _commandWorkflowController = commandWorkflowController;
        _keyboardAcceleratorWorkflowController = keyboardAcceleratorWorkflowController;
        _sidebarChromeController = sidebarChromeController;
        _documentUiController = documentUiController;
        _providers = providers;
        _actions = actions;
    }

    public void Initialize()
    {
        PdfDocumentTabViewModel activeTab = _context.GetActiveTab();
        _tabLifecycleController.ConfigureTabCommands(activeTab);
        _context.Tabs.Add(activeTab);
        activeTab.IsActive = true;
        _actions.BindDocumentTabsSource(_context.Tabs);

        _actions.SetReaderCommands(_commandWorkflowController.CreateAndBind());
        _providers.GetTabCollectionBindingController()?.BindActiveTabCollections(includeThumbnails: false);
        _providers.GetPageSurfaceHandlerController()?.Register();
        _keyboardAcceleratorWorkflowController.Register();

        _sidebarChromeController.SetTab(SidebarTabKeys.Thumbnails, _context.GetIsDarkTheme());
        ReaderChromeWorkflowController? chromeWorkflowController = _providers.GetChromeWorkflowController();
        chromeWorkflowController?.UpdateThemeSurfaces();
        _documentUiController.Update(activeTab, _context.GetActiveTool(), deferHeavyChrome: false);
        chromeWorkflowController?.UpdateCommandState();
        chromeWorkflowController?.UpdateToolbarLayout();
    }
}
