using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium;

public sealed class RenderCoordinator : IDisposable
{
    private readonly PdfRenderScheduler _scheduler = new();

    public bool IsRendering => _scheduler.IsRendering;

    public async Task RunLatestAsync(
        IEnumerable<int> pageQueue,
        Func<int, CancellationToken, Task> renderPageAsync)
    {
        await _scheduler.RunLatestAsync(async context =>
        {
            foreach (int pageIndex in pageQueue)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                if (!context.IsCurrent)
                {
                    return;
                }

                await renderPageAsync(pageIndex, context.CancellationToken);
            }
        });
    }

    public void Cancel()
    {
        _scheduler.Cancel();
    }

    public void Dispose()
    {
        _scheduler.Dispose();
    }
}
