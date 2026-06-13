using System;

namespace WinPDFium;

internal sealed class ReaderRefreshPlanController
{
    private readonly Action<Action> _enqueue;

    public ReaderRefreshPlanController(Action<Action> enqueue)
    {
        _enqueue = enqueue;
    }

    public void ApplySidebarRefreshPlan(
        SidebarRefreshPlan plan,
        Action hookActiveSidebarScrollViewer,
        Action updateSidebarOverlayScrollbar)
    {
        if (plan.HookNow)
        {
            hookActiveSidebarScrollViewer();
        }

        if (plan.UpdateNow)
        {
            updateSidebarOverlayScrollbar();
        }

        if (!plan.HookDeferred && !plan.UpdateDeferred)
        {
            return;
        }

        _enqueue(() =>
        {
            if (plan.HookDeferred)
            {
                hookActiveSidebarScrollViewer();
            }

            if (plan.UpdateDeferred)
            {
                updateSidebarOverlayScrollbar();
            }
        });
    }

    public void ApplyOverlayScrollbarRefreshPlan(
        OverlayScrollbarRefreshPlan plan,
        Action updateOverlayScrollbar)
    {
        if (plan.UpdateNow)
        {
            updateOverlayScrollbar();
        }

        if (plan.UpdateDeferred)
        {
            _enqueue(updateOverlayScrollbar);
        }
    }
}
