using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using System;
using Windows.System;

namespace WinPDFium;

internal sealed class ReaderKeyboardAcceleratorController
{
    private readonly UIElement _target;

    public ReaderKeyboardAcceleratorController(UIElement target)
    {
        _target = target;
    }

    public void Register(ReaderKeyboardAcceleratorActions actions)
    {
        Add(VirtualKey.N, VirtualKeyModifiers.Control, actions.CreateNewTab);
        Add(VirtualKey.O, VirtualKeyModifiers.Control, actions.Open);
        Add(VirtualKey.S, VirtualKeyModifiers.Control, actions.SaveAs);
        Add(VirtualKey.P, VirtualKeyModifiers.Control, actions.Print);
        Add(VirtualKey.F, VirtualKeyModifiers.Control, actions.FocusSearchBox);
        Add(VirtualKey.C, VirtualKeyModifiers.Control, actions.CopyText);
        Add(VirtualKey.Z, VirtualKeyModifiers.Control, actions.UndoAnnotation);
        Add(VirtualKey.W, VirtualKeyModifiers.Control, actions.CloseCurrentDocument);
        Add(VirtualKey.Tab, VirtualKeyModifiers.Control, actions.ActivateNextTab);
        Add(VirtualKey.Tab, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, actions.ActivatePreviousTab);
        Add(VirtualKey.Add, VirtualKeyModifiers.Control, actions.ZoomIn);
        Add((VirtualKey)187, VirtualKeyModifiers.Control, actions.ZoomIn);
        Add(VirtualKey.Subtract, VirtualKeyModifiers.Control, actions.ZoomOut);
        Add((VirtualKey)189, VirtualKeyModifiers.Control, actions.ZoomOut);
        Add(VirtualKey.Number0, VirtualKeyModifiers.Control, actions.ResetZoom);
        Add(VirtualKey.PageUp, VirtualKeyModifiers.None, actions.PreviousPage);
        Add(VirtualKey.PageDown, VirtualKeyModifiers.None, actions.NextPage);
        Add(VirtualKey.Home, VirtualKeyModifiers.Control, actions.FirstPage);
        Add(VirtualKey.End, VirtualKeyModifiers.Control, actions.LastPage);
        Add(VirtualKey.F11, VirtualKeyModifiers.None, actions.ToggleFullscreen);
        Add(VirtualKey.Escape, VirtualKeyModifiers.None, actions.ClearTransientState);
    }

    private void Add(VirtualKey key, VirtualKeyModifiers modifiers, Action action)
    {
        var accelerator = new KeyboardAccelerator
        {
            Key = key,
            Modifiers = modifiers
        };
        accelerator.Invoked += (_, args) =>
        {
            action();
            args.Handled = true;
        };
        _target.KeyboardAccelerators.Add(accelerator);
    }
}

internal sealed record ReaderKeyboardAcceleratorActions(
    Action CreateNewTab,
    Action Open,
    Action SaveAs,
    Action Print,
    Action FocusSearchBox,
    Action CopyText,
    Action UndoAnnotation,
    Action CloseCurrentDocument,
    Action ActivateNextTab,
    Action ActivatePreviousTab,
    Action ZoomIn,
    Action ZoomOut,
    Action ResetZoom,
    Action PreviousPage,
    Action NextPage,
    Action FirstPage,
    Action LastPage,
    Action ToggleFullscreen,
    Action ClearTransientState);
