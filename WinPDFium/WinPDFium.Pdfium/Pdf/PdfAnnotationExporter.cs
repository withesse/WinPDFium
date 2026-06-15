using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using WinPDFium.Native;

namespace WinPDFium.Pdf;

public static class PdfAnnotationExporter
{
    public static async Task ExportAsync(
        string sourcePath,
        string targetPath,
        IReadOnlyList<PdfExportPageAnnotations> pages,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
        {
            throw new ArgumentException("Source PDF path is required.", nameof(sourcePath));
        }

        if (string.IsNullOrWhiteSpace(targetPath))
        {
            throw new ArgumentException("Target PDF path is required.", nameof(targetPath));
        }

        using PdfiumDocument document = await PdfiumDocument.LoadAsync(sourcePath, cancellationToken);
        await PdfiumRuntime.Gate.WaitAsync(cancellationToken);
        try
        {
            foreach (PdfExportPageAnnotations pageAnnotations in pages.Where(page => page.Annotations.Count > 0))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (pageAnnotations.PageIndex < 0 || pageAnnotations.PageIndex >= document.PageCount)
                {
                    continue;
                }

                IntPtr page = PdfiumNative.FPDF_LoadPage(document.Handle, pageAnnotations.PageIndex);
                if (page == IntPtr.Zero)
                {
                    throw new InvalidOperationException($"Failed to load page {pageAnnotations.PageIndex + 1} for annotation export.");
                }

                try
                {
                    foreach (PdfExportAnnotation annotation in pageAnnotations.Annotations)
                    {
                        AddAnnotation(page, annotation);
                    }
                }
                finally
                {
                    PdfiumNative.FPDF_ClosePage(page);
                }
            }

            SaveDocument(document.Handle, targetPath);
        }
        finally
        {
            PdfiumRuntime.Gate.Release();
        }
    }

    private static void AddAnnotation(IntPtr page, PdfExportAnnotation annotation)
    {
        switch (annotation.Kind)
        {
            case PdfExportAnnotationKind.Highlight:
                AddHighlightAnnotation(page, annotation);
                break;
            case PdfExportAnnotationKind.Text:
                AddTextAnnotation(page, annotation);
                break;
            case PdfExportAnnotationKind.Ink:
                AddInkAnnotation(page, annotation);
                break;
        }
    }

    private static void AddHighlightAnnotation(IntPtr page, PdfExportAnnotation annotation)
    {
        IntPtr annot = PdfiumNative.FPDFPage_CreateAnnot(page, PdfiumNative.FPDF_ANNOT_HIGHLIGHT);
        EnsureHandle(annot, "Failed to create highlight annotation.");
        try
        {
            PdfiumNative.FpdfRectF rect = ToNativeRect(annotation.Rect);
            PdfiumNative.FpdfQuadPointsF quad = ToNativeQuad(annotation.Rect);
            Ensure(PdfiumNative.FPDFAnnot_SetRect(annot, ref rect), "Failed to set highlight rectangle.");
            Ensure(PdfiumNative.FPDFAnnot_AppendAttachmentPoints(annot, ref quad), "Failed to set highlight quad points.");
            Ensure(PdfiumNative.FPDFAnnot_SetColor(
                annot,
                PdfiumNative.FPDFANNOT_COLORTYPE_Color,
                255,
                224,
                92,
                118), "Failed to set highlight color.");
            Ensure(PdfiumNative.FPDFAnnot_SetFlags(annot, PdfiumNative.FPDF_ANNOT_FLAG_PRINT), "Failed to set highlight flags.");
        }
        finally
        {
            PdfiumNative.FPDFPage_CloseAnnot(annot);
        }
    }

    private static void AddTextAnnotation(IntPtr page, PdfExportAnnotation annotation)
    {
        IntPtr annot = PdfiumNative.FPDFPage_CreateAnnot(page, PdfiumNative.FPDF_ANNOT_TEXT);
        EnsureHandle(annot, "Failed to create text annotation.");
        try
        {
            PdfiumNative.FpdfRectF rect = ToNativeRect(annotation.Rect);
            Ensure(PdfiumNative.FPDFAnnot_SetRect(annot, ref rect), "Failed to set text annotation rectangle.");
            Ensure(PdfiumNative.FPDFAnnot_SetColor(
                annot,
                PdfiumNative.FPDFANNOT_COLORTYPE_Color,
                0,
                103,
                192,
                255), "Failed to set text annotation color.");

            string contents = string.IsNullOrWhiteSpace(annotation.Label)
                ? "批注"
                : annotation.Label.Trim();
            Ensure(PdfiumNative.FPDFAnnot_SetStringValue(annot, "Contents", contents), "Failed to set annotation contents.");
            Ensure(PdfiumNative.FPDFAnnot_SetStringValue(annot, "T", "WinPDFium"), "Failed to set annotation author.");
            Ensure(PdfiumNative.FPDFAnnot_SetFlags(annot, PdfiumNative.FPDF_ANNOT_FLAG_PRINT), "Failed to set text annotation flags.");
        }
        finally
        {
            PdfiumNative.FPDFPage_CloseAnnot(annot);
        }
    }

    private static void AddInkAnnotation(IntPtr page, PdfExportAnnotation annotation)
    {
        PdfiumNative.FpdfPointF[] points = annotation.Points
            .Select(point => new PdfiumNative.FpdfPointF { X = point.X, Y = point.Y })
            .ToArray();
        if (points.Length < 2)
        {
            return;
        }

        IntPtr annot = PdfiumNative.FPDFPage_CreateAnnot(page, PdfiumNative.FPDF_ANNOT_INK);
        EnsureHandle(annot, "Failed to create ink annotation.");
        try
        {
            PdfiumNative.FpdfRectF rect = ToNativeRect(annotation.Rect);
            Ensure(PdfiumNative.FPDFAnnot_SetRect(annot, ref rect), "Failed to set ink rectangle.");
            Ensure(PdfiumNative.FPDFAnnot_SetColor(
                annot,
                PdfiumNative.FPDFANNOT_COLORTYPE_Color,
                196,
                43,
                28,
                255), "Failed to set ink color.");
            Ensure(PdfiumNative.FPDFAnnot_SetBorder(annot, 0, 0, 2.0f), "Failed to set ink border.");
            if (PdfiumNative.FPDFAnnot_AddInkStroke(annot, points, new UIntPtr((uint)points.Length)) < 0)
            {
                throw new InvalidOperationException("Failed to add ink stroke.");
            }

            Ensure(PdfiumNative.FPDFAnnot_SetFlags(annot, PdfiumNative.FPDF_ANNOT_FLAG_PRINT), "Failed to set ink flags.");
        }
        finally
        {
            PdfiumNative.FPDFPage_CloseAnnot(annot);
        }
    }

    private static void SaveDocument(IntPtr document, string targetPath)
    {
        string? directory = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = Path.Combine(
            string.IsNullOrWhiteSpace(directory) ? Directory.GetCurrentDirectory() : directory,
            $"{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                PdfiumNative.FpdfWriteBlockDelegate writeBlock = (_, data, size) =>
                {
                    try
                    {
                        if (size == 0)
                        {
                            return 1;
                        }

                        if (data == IntPtr.Zero || size > int.MaxValue)
                        {
                            return 0;
                        }

                        int length = checked((int)size);
                        byte[] buffer = ArrayPool<byte>.Shared.Rent(length);
                        try
                        {
                            Marshal.Copy(data, buffer, 0, length);
                            stream.Write(buffer, 0, length);
                        }
                        finally
                        {
                            ArrayPool<byte>.Shared.Return(buffer);
                        }

                        return 1;
                    }
                    catch
                    {
                        return 0;
                    }
                };

                var fileWrite = new PdfiumNative.FpdfFileWrite
                {
                    Version = 1,
                    WriteBlock = Marshal.GetFunctionPointerForDelegate(writeBlock)
                };

                Ensure(PdfiumNative.FPDF_SaveAsCopy(document, ref fileWrite, PdfiumNative.FPDF_NO_INCREMENTAL), "Failed to save PDF copy.");
                GC.KeepAlive(writeBlock);
                stream.Flush(flushToDisk: true);
            }

            File.Move(tempPath, targetPath, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    private static PdfiumNative.FpdfRectF ToNativeRect(PdfExportRect rect)
    {
        return new PdfiumNative.FpdfRectF
        {
            Left = rect.Left,
            Top = rect.Top,
            Right = rect.Right,
            Bottom = rect.Bottom
        };
    }

    private static PdfiumNative.FpdfQuadPointsF ToNativeQuad(PdfExportRect rect)
    {
        return new PdfiumNative.FpdfQuadPointsF
        {
            X1 = rect.Left,
            Y1 = rect.Top,
            X2 = rect.Right,
            Y2 = rect.Top,
            X3 = rect.Left,
            Y3 = rect.Bottom,
            X4 = rect.Right,
            Y4 = rect.Bottom
        };
    }

    private static void EnsureHandle(IntPtr handle, string message)
    {
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void Ensure(bool result, string message)
    {
        if (!result)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
        }
    }
}

public sealed record PdfExportPageAnnotations(
    int PageIndex,
    IReadOnlyList<PdfExportAnnotation> Annotations);

public sealed record PdfExportAnnotation(
    PdfExportAnnotationKind Kind,
    PdfExportRect Rect,
    string Label,
    IReadOnlyList<PdfExportPoint> Points);

public enum PdfExportAnnotationKind
{
    Highlight,
    Text,
    Ink
}

public readonly record struct PdfExportPoint(float X, float Y);

public readonly record struct PdfExportRect(float Left, float Top, float Right, float Bottom)
{
    public bool IsValid => Right > Left && Top > Bottom;
}
