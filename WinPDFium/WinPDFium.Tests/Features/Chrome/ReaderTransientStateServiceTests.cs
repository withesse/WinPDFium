using Xunit;

namespace WinPDFium.Tests;

public sealed class ReaderTransientStateServiceTests
{
    private readonly ReaderTransientStateService _service = new();

    [Fact]
    public void CreateClearAction_PrefersActiveTool()
    {
        ReaderTransientClearAction action = _service.CreateClearAction(
            hasActiveTool: true,
            hasSelectedText: true,
            hasSearchQuery: true);

        Assert.Equal(ReaderTransientClearAction.ClearActiveTool, action);
    }

    [Fact]
    public void CreateClearAction_ClearsSelectionBeforeSearch()
    {
        ReaderTransientClearAction action = _service.CreateClearAction(
            hasActiveTool: false,
            hasSelectedText: true,
            hasSearchQuery: true);

        Assert.Equal(ReaderTransientClearAction.ClearTextSelection, action);
    }

    [Fact]
    public void CreateClearAction_ClearsSearchWhenOnlySearchQueryExists()
    {
        ReaderTransientClearAction action = _service.CreateClearAction(
            hasActiveTool: false,
            hasSelectedText: false,
            hasSearchQuery: true);

        Assert.Equal(ReaderTransientClearAction.ClearSearch, action);
    }

    [Fact]
    public void CreateClearAction_ReturnsNoneWhenNoTransientStateExists()
    {
        ReaderTransientClearAction action = _service.CreateClearAction(
            hasActiveTool: false,
            hasSelectedText: false,
            hasSearchQuery: false);

        Assert.Equal(ReaderTransientClearAction.None, action);
    }
}
