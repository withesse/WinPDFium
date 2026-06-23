using System;
using System.Buffers;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Native;

namespace WinPDFium.Pdf;

public sealed class PdfiumDocument : IDisposable
{
    private readonly byte[]? _data;
    private readonly GCHandle _dataHandle;
    private readonly IPdfRandomAccessSource? _randomAccessSource;
    private readonly GCHandle _randomAccessSourceHandle;
    private readonly PdfiumNative.FpdfGetBlockDelegate? _getBlockDelegate;
    private readonly IntPtr _fileAccessPointer;
    private IntPtr _handle;
    private bool _disposed;

    public IntPtr Handle
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _handle;
        }
    }

    public int PageCount { get; }

    private PdfiumDocument(
        byte[]? data,
        GCHandle dataHandle,
        IPdfRandomAccessSource? randomAccessSource,
        GCHandle randomAccessSourceHandle,
        PdfiumNative.FpdfGetBlockDelegate? getBlockDelegate,
        IntPtr fileAccessPointer,
        IntPtr handle,
        int pageCount)
    {
        _data = data;
        _dataHandle = dataHandle;
        _randomAccessSource = randomAccessSource;
        _randomAccessSourceHandle = randomAccessSourceHandle;
        _getBlockDelegate = getBlockDelegate;
        _fileAccessPointer = fileAccessPointer;
        _handle = handle;
        PageCount = pageCount;
    }

    public static async Task<PdfiumDocument> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        PdfiumRuntime.Initialize();

        if (HttpRangePdfSource.IsSupportedSource(filePath))
        {
            return await LoadFromHttpRangeAsync(filePath, cancellationToken);
        }

        try
        {
            return await LoadFromFileAsync(filePath, cancellationToken);
        }
        catch (InvalidOperationException) when (File.Exists(filePath))
        {
            return await LoadFromMemoryAsync(filePath, cancellationToken);
        }
    }

    private static Task<PdfiumDocument> LoadFromFileAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        return Task.Run(async () =>
        {
            await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntPtr document = PdfiumNative.FPDF_LoadDocument(filePath, IntPtr.Zero);
                if (document == IntPtr.Zero)
                {
                    throw PdfDocumentLoadException.FromNativeError(
                        PdfiumNative.FPDF_GetLastError(),
                        "PDFium failed to load document from file.");
                }

                int pageCount = PdfiumNative.FPDF_GetPageCount(document);
                return new PdfiumDocument(null, default, null, default, null, IntPtr.Zero, document, pageCount);
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }, cancellationToken);
    }

    private static async Task<PdfiumDocument> LoadFromMemoryAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        byte[] data = await File.ReadAllBytesAsync(filePath, cancellationToken);
        var dataHandle = GCHandle.Alloc(data, GCHandleType.Pinned);

        try
        {
            return await Task.Run(async () =>
            {
                await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
                try
                {
                    IntPtr document = PdfiumNative.FPDF_LoadMemDocument(
                        dataHandle.AddrOfPinnedObject(),
                        data.Length,
                        IntPtr.Zero);

                    if (document == IntPtr.Zero)
                    {
                        throw PdfDocumentLoadException.FromNativeError(
                            PdfiumNative.FPDF_GetLastError(),
                            "PDFium failed to load document.");
                    }

                    int pageCount = PdfiumNative.FPDF_GetPageCount(document);
                    return new PdfiumDocument(data, dataHandle, null, default, null, IntPtr.Zero, document, pageCount);
                }
                finally
                {
                    PdfiumRuntime.Gate.Release();
                }
            }, cancellationToken);
        }
        catch
        {
            if (dataHandle.IsAllocated)
            {
                dataHandle.Free();
            }

            throw;
        }
    }

    private static async Task<PdfiumDocument> LoadFromHttpRangeAsync(
        string source,
        CancellationToken cancellationToken)
    {
        HttpRangePdfSource rangeSource = await HttpRangePdfSource.CreateAsync(source, cancellationToken);
        GCHandle sourceHandle = GCHandle.Alloc(rangeSource);
        PdfiumNative.FpdfGetBlockDelegate getBlockDelegate = GetBlock;
        IntPtr callbackPointer = Marshal.GetFunctionPointerForDelegate(getBlockDelegate);
        IntPtr fileAccessPointer = IntPtr.Zero;

        try
        {
            var fileAccess = new PdfiumNative.FpdfFileAccess
            {
                FileLen = checked((uint)rangeSource.Length),
                Param = GCHandle.ToIntPtr(sourceHandle),
                GetBlock = callbackPointer
            };
            fileAccessPointer = Marshal.AllocHGlobal(Marshal.SizeOf<PdfiumNative.FpdfFileAccess>());
            Marshal.StructureToPtr(fileAccess, fileAccessPointer, fDeleteOld: false);

            return await Task.Run(async () =>
            {
                await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    IntPtr document = PdfiumNative.FPDF_LoadCustomDocument(fileAccessPointer, IntPtr.Zero);
                    if (document == IntPtr.Zero)
                    {
                        throw PdfDocumentLoadException.FromNativeError(
                            PdfiumNative.FPDF_GetLastError(),
                            "PDFium failed to load remote range document.");
                    }

                    int pageCount = PdfiumNative.FPDF_GetPageCount(document);
                    return new PdfiumDocument(
                        null,
                        default,
                        rangeSource,
                        sourceHandle,
                        getBlockDelegate,
                        fileAccessPointer,
                        document,
                        pageCount);
                }
                finally
                {
                    PdfiumRuntime.Gate.Release();
                }
            }, cancellationToken);
        }
        catch
        {
            if (fileAccessPointer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(fileAccessPointer);
            }

            if (sourceHandle.IsAllocated)
            {
                sourceHandle.Free();
            }

            rangeSource.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_handle != IntPtr.Zero && PdfiumRuntime.IsInitialized)
        {
            PdfiumRuntime.Gate.Wait();
            try
            {
                PdfiumNative.FPDF_CloseDocument(_handle);
                _handle = IntPtr.Zero;
            }
            finally
            {
                PdfiumRuntime.Gate.Release();
            }
        }

        if (_dataHandle.IsAllocated)
        {
            _dataHandle.Free();
        }

        if (_randomAccessSourceHandle.IsAllocated)
        {
            _randomAccessSourceHandle.Free();
        }

        if (_fileAccessPointer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_fileAccessPointer);
        }

        _randomAccessSource?.Dispose();

        if (_data is not null)
        {
            GC.KeepAlive(_data);
        }

        if (_getBlockDelegate is not null)
        {
            GC.KeepAlive(_getBlockDelegate);
        }
    }

    private static int GetBlock(IntPtr param, uint position, IntPtr buffer, uint size)
    {
        if (size == 0)
        {
            return 1;
        }

        if (size > int.MaxValue)
        {
            return 0;
        }

        byte[] rented = ArrayPool<byte>.Shared.Rent((int)size);
        try
        {
            object? target = GCHandle.FromIntPtr(param).Target;
            if (target is not IPdfRandomAccessSource source)
            {
                return 0;
            }

            int requested = (int)size;
            int read = source.Read(position, rented.AsSpan(0, requested));
            if (read != requested)
            {
                return 0;
            }

            Marshal.Copy(rented, 0, buffer, requested);
            return 1;
        }
        catch
        {
            return 0;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }
    }

}
