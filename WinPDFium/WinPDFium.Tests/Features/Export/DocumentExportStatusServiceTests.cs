using Xunit;

namespace WinPDFium.Tests;

public sealed class DocumentExportStatusServiceTests
{
    [Theory]
    [InlineData(true, "已保存到 copy.pdf，3 处标注已写入 PDF，阅读状态已同步")]
    [InlineData(false, "已保存到 copy.pdf，3 处标注已写入 PDF")]
    public void GetSaveCopyStatus_WhenAnnotationsWritten_ReturnsAnnotationStatus(
        bool stateSaved,
        string expected)
    {
        var service = new DocumentExportStatusService();
        var result = new DocumentExportResult(
            WroteAnnotations: true,
            AnnotationCount: 3,
            SavedToSource: false);

        string status = service.GetSaveCopyStatus("copy.pdf", result, stateSaved);

        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData(true, "原文件阅读状态已同步")]
    [InlineData(false, "原文件无需复制")]
    public void GetSaveCopyStatus_WhenSavedToSource_ReturnsSourceStatus(
        bool stateSaved,
        string expected)
    {
        var service = new DocumentExportStatusService();
        var result = new DocumentExportResult(
            WroteAnnotations: false,
            AnnotationCount: 0,
            SavedToSource: true);

        string status = service.GetSaveCopyStatus("source.pdf", result, stateSaved);

        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData(true, "已保存到 copy.pdf，阅读状态已同步")]
    [InlineData(false, "已保存到 copy.pdf")]
    public void GetSaveCopyStatus_WhenCopiedToNewFile_ReturnsCopyStatus(
        bool stateSaved,
        string expected)
    {
        var service = new DocumentExportStatusService();
        var result = new DocumentExportResult(
            WroteAnnotations: false,
            AnnotationCount: 0,
            SavedToSource: false);

        string status = service.GetSaveCopyStatus("copy.pdf", result, stateSaved);

        Assert.Equal(expected, status);
    }
}
