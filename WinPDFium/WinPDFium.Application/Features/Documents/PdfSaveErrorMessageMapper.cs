using System;
using System.IO;

namespace WinPDFium;

/// <summary>
/// Maps an exception raised while saving a copy / exporting a document to a clear,
/// user-facing message. Pure and fully unit-testable; the WinUI save path uses it instead
/// of surfacing raw technical exception text.
/// </summary>
public static class PdfSaveErrorMessageMapper
{
    public static string ToUserMessage(Exception exception)
    {
        return exception switch
        {
            UnauthorizedAccessException => "无法保存：没有权限写入目标位置，请选择其他位置或检查权限。",
            DirectoryNotFoundException => "无法保存：目标位置不存在，请选择其他位置。",
            // A sharing violation (target open in another viewer) surfaces as IOException.
            IOException => "无法保存：目标文件可能正被其他程序占用，请关闭后重试。",
            _ => "无法保存此文档，请重试。",
        };
    }
}
