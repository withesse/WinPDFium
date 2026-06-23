using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace WinPDFium;

internal sealed class ReaderPageNumberInputController
{
    private readonly PageNavigationService _pageNavigationService;
    private readonly Func<bool> _isUpdatingUi;
    private readonly Action<bool> _setIsUpdatingUi;
    private readonly Func<(string Text, int SelectionStart)> _getPageNumberInput;
    private readonly Action<string, int> _applyPageNumberInput;
    private readonly Func<Task> _commitPageNumberAsync;

    public ReaderPageNumberInputController(
        PageNavigationService pageNavigationService,
        Func<bool> isUpdatingUi,
        Action<bool> setIsUpdatingUi,
        Func<(string Text, int SelectionStart)> getPageNumberInput,
        Action<string, int> applyPageNumberInput,
        Func<Task> commitPageNumberAsync)
    {
        _pageNavigationService = pageNavigationService;
        _isUpdatingUi = isUpdatingUi;
        _setIsUpdatingUi = setIsUpdatingUi;
        _getPageNumberInput = getPageNumberInput;
        _applyPageNumberInput = applyPageNumberInput;
        _commitPageNumberAsync = commitPageNumberAsync;
    }

    public async Task HandleKeyDownAsync(KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        await _commitPageNumberAsync();
    }

    public async Task HandleLostFocusAsync()
    {
        await _commitPageNumberAsync();
    }

    public void HandleTextChanged()
    {
        if (_isUpdatingUi())
        {
            return;
        }

        (string text, int selectionStart) = _getPageNumberInput();
        PageNumberInputSanitizeResult result = _pageNavigationService.SanitizePageNumberInput(
            text,
            selectionStart);
        if (!result.Changed)
        {
            return;
        }

        _setIsUpdatingUi(true);
        try
        {
            _applyPageNumberInput(result.Text, result.SelectionStart);
        }
        finally
        {
            _setIsUpdatingUi(false);
        }
    }
}
