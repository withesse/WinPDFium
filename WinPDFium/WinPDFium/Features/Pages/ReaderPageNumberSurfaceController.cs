using Microsoft.UI.Xaml.Controls;

namespace WinPDFium;

internal sealed class ReaderPageNumberSurfaceController
{
    private readonly TextBox _pageNumberBox;

    public ReaderPageNumberSurfaceController(TextBox pageNumberBox)
    {
        _pageNumberBox = pageNumberBox;
    }

    public void ApplyCanEdit(bool canEdit)
    {
        _pageNumberBox.IsEnabled = canEdit;
    }

    public void ApplyText(string text)
    {
        _pageNumberBox.Text = text;
    }

    public (string Text, int SelectionStart) GetInput()
    {
        return (_pageNumberBox.Text, _pageNumberBox.SelectionStart);
    }

    public void ApplyInput(string text, int selectionStart)
    {
        _pageNumberBox.Text = text;
        _pageNumberBox.SelectionStart = selectionStart;
    }
}
