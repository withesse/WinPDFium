using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderSidebarNavigationHandlerController
{
    private readonly ReaderSidebarView _sidebar;
    private readonly Func<object?, Task> _navigateFromItem;

    public ReaderSidebarNavigationHandlerController(
        ReaderSidebarView sidebar,
        Func<object?, Task> navigateFromItem)
    {
        _sidebar = sidebar;
        _navigateFromItem = navigateFromItem;
    }

    public void Register()
    {
        _sidebar.SidebarItemClick += HandleSidebarItemClick;
    }

    private async void HandleSidebarItemClick(object sender, ItemClickEventArgs e)
    {
        await _navigateFromItem(e.ClickedItem);
    }
}
