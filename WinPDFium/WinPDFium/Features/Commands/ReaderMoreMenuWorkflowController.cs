using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium;

internal sealed class ReaderMoreMenuWorkflowController
{
    private readonly ReaderMoreMenuController _moreMenuController;
    private readonly Func<PdfDocumentTabViewModel> _getActiveTab;
    private readonly Func<int> _getTabCount;
    private readonly Func<string?> _getActiveTool;
    private readonly Action<MenuFlyout> _showMenu;
    private readonly ReaderMoreMenuActions _actions;

    public ReaderMoreMenuWorkflowController(
        ReaderMoreMenuController moreMenuController,
        Func<PdfDocumentTabViewModel> getActiveTab,
        Func<int> getTabCount,
        Func<string?> getActiveTool,
        Action<MenuFlyout> showMenu,
        ReaderMoreMenuActions actions)
    {
        _moreMenuController = moreMenuController;
        _getActiveTab = getActiveTab;
        _getTabCount = getTabCount;
        _getActiveTool = getActiveTool;
        _showMenu = showMenu;
        _actions = actions;
    }

    public void Show()
    {
        _moreMenuController.ShowForTab(
            _getActiveTab(),
            _getTabCount(),
            _getActiveTool(),
            _actions,
            _showMenu);
    }
}
