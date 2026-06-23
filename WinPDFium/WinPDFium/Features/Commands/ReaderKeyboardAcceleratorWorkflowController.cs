using System;

namespace WinPDFium;

internal sealed class ReaderKeyboardAcceleratorWorkflowController
{
    private readonly Func<ReaderKeyboardAcceleratorController?> _getKeyboardAcceleratorController;
    private readonly ReaderKeyboardAcceleratorActions _actions;

    public ReaderKeyboardAcceleratorWorkflowController(
        Func<ReaderKeyboardAcceleratorController?> getKeyboardAcceleratorController,
        ReaderKeyboardAcceleratorActions actions)
    {
        _getKeyboardAcceleratorController = getKeyboardAcceleratorController;
        _actions = actions;
    }

    public void Register()
    {
        _getKeyboardAcceleratorController()?.Register(_actions);
    }
}
