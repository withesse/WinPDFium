using System.Threading;
using WinPDFium.Native;

namespace WinPDFium.Pdf;

public static class PdfiumRuntime
{
    private static readonly object LifetimeLock = new();
    private static int _initialized;

    public static SemaphoreSlim Gate { get; } = new(1, 1);

    public static bool IsInitialized => Volatile.Read(ref _initialized) == 1;

    public static void Initialize()
    {
        if (IsInitialized)
        {
            return;
        }

        lock (LifetimeLock)
        {
            if (IsInitialized)
            {
                return;
            }

            PdfiumNative.FPDF_InitLibrary();
            Volatile.Write(ref _initialized, 1);
        }
    }

    public static void Shutdown()
    {
        lock (LifetimeLock)
        {
            if (!IsInitialized)
            {
                return;
            }

            Gate.Wait();
            try
            {
                PdfiumNative.FPDF_DestroyLibrary();
                Volatile.Write(ref _initialized, 0);
            }
            finally
            {
                Gate.Release();
            }
        }
    }
}
