using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace WinPDFium;

internal sealed class ReaderFocusController
{
    private readonly FrameworkElement _root;

    public ReaderFocusController(FrameworkElement root)
    {
        _root = root;
    }

    public bool IsTextInputFocused()
    {
        return FocusManager.GetFocusedElement(_root.XamlRoot) is TextBox;
    }
}
