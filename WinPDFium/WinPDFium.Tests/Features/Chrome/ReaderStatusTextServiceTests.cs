using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderStatusTextServiceTests
{
    [Fact]
    public void GeneralReaderMessages_ReturnExpectedText()
    {
        var service = new ReaderStatusTextService();

        Assert.Equal("已新建标签页", service.NewTabCreated());
        Assert.Equal("批注已添加", service.CommentAnnotationAdded());
        Assert.Equal("阅读状态恢复失败", service.DocumentStateRestoreFailed());
        Assert.Equal("批注恢复失败", service.AnnotationRestoreFailed());
        Assert.Equal("阅读状态已保存", service.DocumentStateSaved());
        Assert.Equal("阅读状态保存失败", service.DocumentStateSaveFailed());
        Assert.Equal("书签已清空", service.BookmarksCleared());
    }

    [Theory]
    [InlineData("高亮", "高亮已添加")]
    [InlineData("手写", "手写已添加")]
    [InlineData(null, "已添加")]
    public void DefaultAnnotationAdded_UsesToolName(
        string? activeTool,
        string expected)
    {
        var service = new ReaderStatusTextService();

        Assert.Equal(expected, service.DefaultAnnotationAdded(activeTool));
    }

    [Fact]
    public void TextSelectionMessages_ReturnExpectedText()
    {
        var service = new ReaderStatusTextService();

        Assert.Equal("文本选择已清除", service.TextSelectionCleared());
        Assert.Equal("正在选择文本...", service.TextSelectionStarted());
        Assert.Equal("未选择文本", service.NoTextSelected());
        Assert.Equal("已复制所选文本", service.SelectedTextCopied());
    }

    [Theory]
    [InlineData("hello   world", "已选择文本：hello w...")]
    [InlineData("   ", "已选择文本：选中文本")]
    [InlineData("abcdefghijklmnopqrstuvwxyz", "已选择文本：abcdefg...")]
    public void TextSelected_NormalizesPreviewText(string text, string expected)
    {
        var service = new ReaderStatusTextService();

        string status = service.TextSelected(text, maxLength: 10);

        Assert.Equal(expected, status);
    }

    [Fact]
    public void CopyPageMessages_UseOneBasedPageNumber()
    {
        var service = new ReaderStatusTextService();

        Assert.Equal("第 3 页没有可复制文本", service.CurrentPageHasNoCopyableText(2));
        Assert.Equal("已复制第 3 页文本", service.CurrentPageTextCopied(2));
    }

    [Theory]
    [InlineData("手写", "手写轨迹已添加")]
    [InlineData("高亮", "高亮已添加")]
    [InlineData(null, "高亮已添加")]
    public void AnnotationGestureCompleted_ReturnsToolSpecificText(
        string? activeTool,
        string expected)
    {
        var service = new ReaderStatusTextService();

        Assert.Equal(expected, service.AnnotationGestureCompleted(activeTool));
    }

    [Fact]
    public void AnnotationMessages_UseOneBasedPageNumberAndCounts()
    {
        var service = new ReaderStatusTextService();

        Assert.Equal("已撤销第 2 页上一处标注", service.AnnotationUndone(1));
        Assert.Equal("已清除第 2 页 4 处标注", service.CurrentPageAnnotationsCleared(1, 4));
        Assert.Equal("已清除全部 9 处标注", service.AllAnnotationsCleared(9));
    }
}
