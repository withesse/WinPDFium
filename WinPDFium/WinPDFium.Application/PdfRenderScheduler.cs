using System;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium;

internal sealed class PdfRenderScheduler : IDisposable
{
    private readonly object _sync = new();
    private CancellationTokenSource? _activeCancellation;
    private int _version;

    public bool IsRendering
    {
        get
        {
            lock (_sync)
            {
                return _activeCancellation is not null;
            }
        }
    }

    public async Task RunLatestAsync(Func<PdfRenderScheduleContext, Task> action)
    {
        PdfRenderScheduleContext context = BeginLatest();
        try
        {
            await action(context);
        }
        finally
        {
            Complete(context);
        }
    }

    public void Cancel()
    {
        CancellationTokenSource? cancellation;
        lock (_sync)
        {
            cancellation = _activeCancellation;
        }

        cancellation?.Cancel();
    }

    private PdfRenderScheduleContext BeginLatest()
    {
        CancellationTokenSource? previous;
        CancellationTokenSource current = new();
        int version;

        lock (_sync)
        {
            previous = _activeCancellation;
            _activeCancellation = current;
            version = ++_version;
        }

        previous?.Cancel();
        previous?.Dispose();
        return new PdfRenderScheduleContext(version, current.Token, IsCurrent);
    }

    private void Complete(PdfRenderScheduleContext context)
    {
        CancellationTokenSource? toDispose = null;
        lock (_sync)
        {
            if (_activeCancellation is not null && _version == context.Version)
            {
                toDispose = _activeCancellation;
                _activeCancellation = null;
            }
        }

        toDispose?.Dispose();
    }

    private bool IsCurrent(int version)
    {
        lock (_sync)
        {
            return _activeCancellation is not null && _version == version;
        }
    }

    public void Dispose()
    {
        CancellationTokenSource? cancellation;
        lock (_sync)
        {
            cancellation = _activeCancellation;
            _activeCancellation = null;
        }

        cancellation?.Cancel();
        cancellation?.Dispose();
    }
}

internal readonly record struct PdfRenderScheduleContext(
    int Version,
    CancellationToken CancellationToken,
    Func<int, bool> IsCurrentVersion)
{
    public bool IsCurrent => IsCurrentVersion(Version);
}
