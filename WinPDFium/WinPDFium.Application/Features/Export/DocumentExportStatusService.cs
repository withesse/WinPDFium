namespace WinPDFium;

public sealed class DocumentExportStatusService
{
    public string GetSaveCopyStatus(
        string targetFileName,
        DocumentExportResult exportResult,
        bool stateSaved)
    {
        if (exportResult.WroteAnnotations)
        {
            return stateSaved
                ? $"已保存到 {targetFileName}，{exportResult.AnnotationCount} 处标注已写入 PDF，阅读状态已同步"
                : $"已保存到 {targetFileName}，{exportResult.AnnotationCount} 处标注已写入 PDF";
        }

        if (exportResult.SavedToSource)
        {
            return stateSaved ? "原文件阅读状态已同步" : "原文件无需复制";
        }

        return stateSaved
            ? $"已保存到 {targetFileName}，阅读状态已同步"
            : $"已保存到 {targetFileName}";
    }
}
