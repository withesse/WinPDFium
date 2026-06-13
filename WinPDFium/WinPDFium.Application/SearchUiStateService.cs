using System;

namespace WinPDFium;

public sealed class SearchUiStateService
{
    public int GetRelativeHitIndex(
        int activeIndex,
        int hitCount,
        int delta)
    {
        if (hitCount <= 0)
        {
            return -1;
        }

        return activeIndex < 0
            ? 0
            : (activeIndex + delta + hitCount) % hitCount;
    }

    public SearchUiState CreateState(
        bool hasQuery,
        int hitCount,
        int activeIndex,
        int resultDisplayLimit)
    {
        string statusText = string.Empty;
        if (hitCount == 0)
        {
            statusText = hasQuery ? "无结果" : string.Empty;
        }
        else
        {
            int active = Math.Clamp(activeIndex, 0, hitCount - 1);
            string overflowSuffix = hitCount >= resultDisplayLimit ? "+" : string.Empty;
            statusText = $"{active + 1}/{hitCount}{overflowSuffix}";
        }

        return new SearchUiState(
            ShowQueryControls: hasQuery,
            StatusText: statusText,
            CanNavigate: hitCount > 0);
    }

    public SearchSessionStartState CreateSessionStartState(
        string? query,
        bool hasDocument)
    {
        string nextQuery = query ?? string.Empty;
        bool shouldSearch = hasDocument && !string.IsNullOrWhiteSpace(nextQuery);
        return new SearchSessionStartState(
            Query: nextQuery,
            ShouldSearch: shouldSearch,
            ActiveSearchIndex: -1,
            SearchStatusText: shouldSearch ? "搜索中..." : string.Empty);
    }

    public SearchTextChangeState CreateTextChangeState(
        string? query,
        bool isUpdatingUi)
    {
        return isUpdatingUi
            ? new SearchTextChangeState(false, string.Empty)
            : new SearchTextChangeState(true, query ?? string.Empty);
    }

    public SearchBoxVisualState CreateSearchBoxVisualState(
        bool isFocused,
        ReaderThemePalette palette)
    {
        return new SearchBoxVisualState(
            BorderBrushResourceKey: isFocused ? "ReaderAccentBrush" : "ReaderStrokeBrush",
            BackgroundHex: isFocused
                ? palette.SearchBoxFocusedBackground
                : palette.SearchBoxIdleBackground);
    }
}

public readonly record struct SearchUiState(
    bool ShowQueryControls,
    string StatusText,
    bool CanNavigate);

public readonly record struct SearchSessionStartState(
    string Query,
    bool ShouldSearch,
    int ActiveSearchIndex,
    string SearchStatusText);

public readonly record struct SearchTextChangeState(
    bool ShouldRunSearch,
    string Query);

public readonly record struct SearchBoxVisualState(
    string BorderBrushResourceKey,
    string BackgroundHex);
