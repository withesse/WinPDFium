using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderDocumentUiStateServiceTests
{
    [Fact]
    public void CreateState_WithoutDocumentUsesEmptyDocumentText()
    {
        var service = new ReaderDocumentUiStateService();

        ReaderDocumentUiState state = service.CreateState(
            documentName: "未打开文档",
            hasDocument: false,
            pageIndex: 4,
            pageCount: 10,
            zoom: 1.0,
            rotationDegrees: 0,
            activeTool: null);

        Assert.Equal("未打开文档", state.TitleText);
        Assert.Equal("未打开文档", state.StatusDocumentText);
        Assert.Equal("0", state.PageNumberBoxText);
        Assert.Equal("/ 0", state.PageCountText);
        Assert.Equal(100, state.ZoomSliderValue);
        Assert.Equal(string.Empty, state.StatusPagePrefixText);
        Assert.Equal(string.Empty, state.StatusPageNumberText);
        Assert.Equal("未打开文档", state.StatusPageTotalText);
        Assert.Equal("0°", state.StatusRotationText);
        Assert.Equal("已就绪", state.StatusToolText);
        Assert.Contains("100", state.ZoomText);
    }

    [Fact]
    public void CreateState_WithDocumentReturnsReaderChromeText()
    {
        var service = new ReaderDocumentUiStateService();

        ReaderDocumentUiState state = service.CreateState(
            documentName: "sample.pdf",
            hasDocument: true,
            pageIndex: 2,
            pageCount: 8,
            zoom: 1.25,
            rotationDegrees: 90,
            activeTool: "高亮");

        Assert.Equal("sample.pdf", state.TitleText);
        Assert.Equal("sample.pdf", state.StatusDocumentText);
        Assert.Equal("3", state.PageNumberBoxText);
        Assert.Equal("/ 8", state.PageCountText);
        Assert.Equal(125, state.ZoomSliderValue);
        Assert.Equal("第 ", state.StatusPagePrefixText);
        Assert.Equal("3", state.StatusPageNumberText);
        Assert.Equal(" 页 · 共 8 页", state.StatusPageTotalText);
        Assert.Equal("90°", state.StatusRotationText);
        Assert.Equal("高亮工具已启用", state.StatusToolText);
        Assert.Contains("125", state.ZoomText);
        Assert.Equal(state.ZoomText, state.StatusZoomText);
    }

    [Theory]
    [InlineData(-1, "1")]
    [InlineData(100, "8")]
    public void CreateState_ClampsPageIndexForDisplay(int pageIndex, string pageNumberText)
    {
        var service = new ReaderDocumentUiStateService();

        ReaderDocumentUiState state = service.CreateState(
            documentName: "sample.pdf",
            hasDocument: true,
            pageIndex: pageIndex,
            pageCount: 8,
            zoom: 1.0,
            rotationDegrees: 0,
            activeTool: null);

        Assert.Equal(pageNumberText, state.PageNumberBoxText);
        Assert.Equal(pageNumberText, state.StatusPageNumberText);
    }
}
