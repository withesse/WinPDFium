using System;

namespace WinPDFium.Pdf;

/// <summary>
/// Categories of PDFium document load failure, derived from <c>FPDF_GetLastError</c>.
/// Lets the UI map a failure to a clear, user-facing message without parsing strings.
/// </summary>
public enum PdfLoadError
{
    Unknown,
    FileAccess,
    Format,
    Password,
    Security,
    Page,
}

/// <summary>
/// Thrown when PDFium fails to open a document. Subclasses <see cref="InvalidOperationException"/>
/// so existing load fallbacks (e.g. file → in-memory) that catch
/// <see cref="InvalidOperationException"/> keep working unchanged.
/// </summary>
public sealed class PdfDocumentLoadException : InvalidOperationException
{
    public PdfDocumentLoadException(PdfLoadError error, uint nativeErrorCode, string message)
        : base(message)
    {
        Error = error;
        NativeErrorCode = nativeErrorCode;
    }

    /// <summary>Coarse category used for user-facing messaging.</summary>
    public PdfLoadError Error { get; }

    /// <summary>Raw <c>FPDF_GetLastError</c> code, preserved for diagnostics.</summary>
    public uint NativeErrorCode { get; }

    /// <summary>
    /// Builds a load exception from a native error code, attaching a technical message
    /// (the supplied <paramref name="context"/> plus the decoded native error).
    /// </summary>
    public static PdfDocumentLoadException FromNativeError(uint nativeErrorCode, string context)
    {
        return new PdfDocumentLoadException(
            Classify(nativeErrorCode),
            nativeErrorCode,
            $"{context} Error={nativeErrorCode} ({DescribeError(nativeErrorCode)}).");
    }

    /// <summary>Maps a native <c>FPDF_GetLastError</c> code to a <see cref="PdfLoadError"/> category.</summary>
    public static PdfLoadError Classify(uint nativeErrorCode) => nativeErrorCode switch
    {
        2 => PdfLoadError.FileAccess,
        3 => PdfLoadError.Format,
        4 => PdfLoadError.Password,
        5 => PdfLoadError.Security,
        6 => PdfLoadError.Page,
        _ => PdfLoadError.Unknown,
    };

    private static string DescribeError(uint error) => error switch
    {
        0 => "success",
        1 => "unknown error",
        2 => "file access error",
        3 => "format error",
        4 => "password required or incorrect password",
        5 => "security error",
        6 => "page error",
        _ => "unrecognized error",
    };
}
