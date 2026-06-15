using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using WinPDFium.Controls;

namespace WinPDFium;

internal sealed class ReaderCommandInputHandlerController
{
    private readonly ReaderCommandBarView _commandBar;
    private readonly ReaderStatusBarView _statusBar;
    private readonly ReaderPageNumberInputController _pageNumberInputController;
    private readonly ReaderSearchBoxController _searchBoxController;
    private readonly ReaderViewportInteractionController _viewportInteractionController;
    private readonly Action _updateToolbarLayout;
    private readonly Func<bool, bool, System.Threading.Tasks.Task> _onSearchMatchOptionsChanged;

    public ReaderCommandInputHandlerController(
        ReaderCommandBarView commandBar,
        ReaderStatusBarView statusBar,
        ReaderPageNumberInputController pageNumberInputController,
        ReaderSearchBoxController searchBoxController,
        ReaderViewportInteractionController viewportInteractionController,
        Action updateToolbarLayout,
        Func<bool, bool, System.Threading.Tasks.Task> onSearchMatchOptionsChanged)
    {
        _commandBar = commandBar;
        _statusBar = statusBar;
        _pageNumberInputController = pageNumberInputController;
        _searchBoxController = searchBoxController;
        _viewportInteractionController = viewportInteractionController;
        _updateToolbarLayout = updateToolbarLayout;
        _onSearchMatchOptionsChanged = onSearchMatchOptionsChanged;
    }

    public void Register()
    {
        _commandBar.CommandBarSizeChanged += HandleCommandBarSizeChanged;
        _commandBar.PageNumberBox.KeyDown += HandlePageNumberKeyDown;
        _commandBar.PageNumberBox.LostFocus += HandlePageNumberLostFocus;
        _commandBar.PageNumberBox.TextChanged += HandlePageNumberTextChanged;
        _commandBar.SearchBox.QueryTextChanged += HandleSearchQueryTextChanged;
        _commandBar.SearchBox.MatchOptionsChanged += HandleSearchMatchOptionsChanged;
        _commandBar.SearchBox.QueryGotFocus += HandleSearchQueryGotFocus;
        _commandBar.SearchBox.QueryLostFocus += HandleSearchQueryLostFocus;
        _commandBar.ZoomText.Tapped += HandleZoomTextTapped;
        _statusBar.ZoomSliderValueChanged += HandleZoomSliderValueChanged;
    }

    private void HandleCommandBarSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _updateToolbarLayout();
    }

    private async void HandlePageNumberKeyDown(object sender, KeyRoutedEventArgs e)
    {
        await _pageNumberInputController.HandleKeyDownAsync(e);
    }

    private async void HandlePageNumberLostFocus(object sender, RoutedEventArgs e)
    {
        await _pageNumberInputController.HandleLostFocusAsync();
    }

    private void HandlePageNumberTextChanged(object sender, TextChangedEventArgs e)
    {
        _pageNumberInputController.HandleTextChanged();
    }

    private async void HandleSearchQueryTextChanged(object sender, TextChangedEventArgs e)
    {
        await _searchBoxController.HandleQueryTextChangedAsync();
    }

    private async void HandleSearchMatchOptionsChanged(object sender, RoutedEventArgs e)
    {
        await _onSearchMatchOptionsChanged(_commandBar.SearchBox.MatchCase, _commandBar.SearchBox.MatchWholeWord);
    }

    private void HandleSearchQueryGotFocus(object sender, RoutedEventArgs e)
    {
        _searchBoxController.HandleQueryGotFocus();
    }

    private void HandleSearchQueryLostFocus(object sender, RoutedEventArgs e)
    {
        _searchBoxController.HandleQueryLostFocus();
    }

    private async void HandleZoomTextTapped(object sender, TappedRoutedEventArgs e)
    {
        await _viewportInteractionController.HandleZoomTextTappedAsync(e);
    }

    private async void HandleZoomSliderValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        await _viewportInteractionController.HandleZoomSliderValueChangedAsync(e);
    }
}
