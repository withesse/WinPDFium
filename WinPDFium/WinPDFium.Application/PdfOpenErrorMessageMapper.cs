using System;
using System.IO;
using WinPDFium.Pdf;

namespace WinPDFium;

/// <summary>
/// Maps an exception raised while opening a document to a clear, user-facing message.
/// Pure and fully unit-testable; the WinUI open-failure path uses it instead of surfacing
/// raw technical exception text.
/// </summary>
public static class PdfOpenErrorMessageMapper
{
    public static string ToUserMessage(Exception exception)
    {
        return exception switch
        {
            PdfDocumentLoadException load => MapLoadError(load.Error),
            FileNotFoundException => "找不到该文件，它可能已被移动或删除。",
            DirectoryNotFoundException => "找不到该文件所在的位置。",
            UnauthorizedAccessException => "没有权限访问该文件，请检查文件权限后重试。",
            IOException => "无法读取该文件，它可能正被其他程序占用。",
            _ => "无法打开此文档，请确认文件有效后重试。",
        };
    }

    private static string MapLoadError(PdfLoadError error) => error switch
    {
        PdfLoadError.Password => "此 PDF 受密码保护，暂不支持打开。",
        PdfLoadError.Format => "无法打开此 PDF：文件已损坏或格式不受支持。",
        PdfLoadError.FileAccess => "无法访问该 PDF 文件，请确认文件存在且未被占用。",
        PdfLoadError.Security => "此 PDF 的安全设置不允许打开。",
        PdfLoadError.Page => "无法打开此 PDF：文档页面已损坏。",
        _ => "无法打开此 PDF，请确认文件有效后重试。",
    };
}
