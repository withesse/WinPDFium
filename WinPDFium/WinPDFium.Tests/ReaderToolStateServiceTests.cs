using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderToolStateServiceTests
{
    [Theory]
    [InlineData("高亮", true, false, false, "高亮工具已启用")]
    [InlineData("批注", false, true, false, "批注工具已启用")]
    [InlineData("手写", false, false, true, "手写工具已启用")]
    [InlineData(null, false, false, false, "已就绪")]
    [InlineData("未知", false, false, false, "已就绪")]
    public void CreateState_ReturnsToolButtonStateAndStatusText(
        string? tool,
        bool highlightChecked,
        bool commentChecked,
        bool inkChecked,
        string statusText)
    {
        var service = new ReaderToolStateService();

        ReaderToolState state = service.CreateState(tool);

        Assert.Equal(highlightChecked, state.HighlightChecked);
        Assert.Equal(commentChecked, state.CommentChecked);
        Assert.Equal(inkChecked, state.InkChecked);
        Assert.Equal(statusText, state.StatusText);
    }

    [Fact]
    public void ToggleTool_EnablesRequestedToolAndClearsTextSelection()
    {
        var service = new ReaderToolStateService();

        ReaderToolState state = service.ToggleTool(activeTool: null, requestedTool: "高亮");

        Assert.Equal("高亮", state.ActiveTool);
        Assert.True(state.HighlightChecked);
        Assert.True(state.ShouldClearTextSelection);
    }

    [Fact]
    public void ToggleTool_DisablesWhenRequestedToolIsAlreadyActive()
    {
        var service = new ReaderToolStateService();

        ReaderToolState state = service.ToggleTool(activeTool: "批注", requestedTool: "批注");

        Assert.Null(state.ActiveTool);
        Assert.False(state.CommentChecked);
        Assert.False(state.ShouldClearTextSelection);
        Assert.Equal("已就绪", state.StatusText);
    }

    [Fact]
    public void ToggleTool_UnknownToolClearsActiveToolWithoutSelectionClear()
    {
        var service = new ReaderToolStateService();

        ReaderToolState state = service.ToggleTool(activeTool: "手写", requestedTool: "未知");

        Assert.Null(state.ActiveTool);
        Assert.False(state.InkChecked);
        Assert.False(state.ShouldClearTextSelection);
    }
}
