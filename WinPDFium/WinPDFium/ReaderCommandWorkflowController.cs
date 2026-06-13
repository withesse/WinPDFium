using System;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class ReaderCommandWorkflowController
{
    private readonly Func<ReaderCommandBindingController?> _getCommandBindingController;
    private readonly ReaderCommandActions _actions;

    public ReaderCommandWorkflowController(
        Func<ReaderCommandBindingController?> getCommandBindingController,
        ReaderCommandActions actions)
    {
        _getCommandBindingController = getCommandBindingController;
        _actions = actions;
    }

    public ReaderCommands CreateAndBind()
    {
        var commands = new ReaderCommands(_actions);

        _getCommandBindingController()?.Bind(commands);
        return commands;
    }
}
