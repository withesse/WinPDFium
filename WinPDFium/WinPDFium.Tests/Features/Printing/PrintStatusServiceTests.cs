using WinPDFium;
using Xunit;

namespace WinPDFium.Tests;

public sealed class PrintStatusServiceTests
{
    [Theory]
    [InlineData(PrintCompletionKind.Submitted, "打印任务已提交")]
    [InlineData(PrintCompletionKind.Canceled, "打印已取消")]
    [InlineData(PrintCompletionKind.Failed, "打印失败")]
    [InlineData(PrintCompletionKind.Unknown, "打印流程已结束")]
    public void GetCompletionStatus_ReturnsExpectedText(
        PrintCompletionKind completion,
        string expected)
    {
        var service = new PrintStatusService();

        Assert.Equal(expected, service.GetCompletionStatus(completion));
    }

    [Fact]
    public void GetPreviewRenderFailedStatus_IncludesMessage()
    {
        var service = new PrintStatusService();

        Assert.Equal(
            "打印预览渲染失败：boom",
            service.GetPreviewRenderFailedStatus("boom"));
    }

    [Fact]
    public void GetPageGenerationFailedStatus_IncludesMessage()
    {
        var service = new PrintStatusService();

        Assert.Equal(
            "打印页面生成失败：boom",
            service.GetPageGenerationFailedStatus("boom"));
    }
}
