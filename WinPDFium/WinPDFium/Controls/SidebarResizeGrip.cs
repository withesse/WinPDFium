using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium.Controls;

/// <summary>
/// A thin draggable strip placed at the sidebar/document boundary. Subclasses <see cref="Grid"/>
/// so a transparent background is hit-testable, and carries the horizontal-resize cursor; the
/// actual column resizing is driven by <see cref="WinPDFium.ReaderSidebarResizeController"/>.
/// </summary>
public sealed class SidebarResizeGrip : Grid
{
    public SidebarResizeGrip()
    {
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
    }
}
