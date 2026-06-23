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
        await RunLatestAsync<int>(pageQueue, renderPageAsync);
    }

    public async Task RunLatestAsync<TWorkItem>(
        IEnumerable<TWorkItem> workQueue,
        Func<TWorkItem, CancellationToken, Task> renderWorkItemAsync)
    {
        await _scheduler.RunLatestAsync(async context =>
        {
            foreach (TWorkItem workItem in workQueue)
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                if (!context.IsCurrent)
                {
                    return;
                }

                await renderWorkItemAsync(workItem, context.CancellationToken);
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
