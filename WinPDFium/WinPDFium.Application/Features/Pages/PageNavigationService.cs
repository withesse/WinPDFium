using System;
using System.Linq;

namespace WinPDFium;

public sealed class PageNavigationService
{
    public PageNumberInputSanitizeResult SanitizePageNumberInput(
        string text,
        int selectionStart)
    {
        string digitsOnly = new(text.Where(char.IsDigit).ToArray());
        if (string.Equals(text, digitsOnly, StringComparison.Ordinal))
        {
            return new PageNumberInputSanitizeResult(false, text, selectionStart);
        }

        int originalSelectionStart = Math.Clamp(selectionStart, 0, text.Length);
        int nextSelectionStart = text
            .Take(originalSelectionStart)
            .Count(char.IsDigit);
        return new PageNumberInputSanitizeResult(true, digitsOnly, nextSelectionStart);
    }

    public int ClampPageIndex(int requestedPageIndex, int pageCount)
    {
        return pageCount <= 0
            ? 0
            : Math.Clamp(requestedPageIndex, 0, pageCount - 1);
    }

    public PageNumberCommitResult CommitPageNumber(
        string? text,
        int pageCount)
    {
        if (pageCount <= 0 || !int.TryParse(text, out int pageNumber))
        {
            return new PageNumberCommitResult(false, 0);
        }

        return new PageNumberCommitResult(
            ShouldNavigate: true,
            PageIndex: ClampPageIndex(pageNumber - 1, pageCount));
    }

    public PageListNavigationResult CreateSelectionNavigation(
        object? selectedItem,
        bool isUpdatingSelection)
    {
        return isUpdatingSelection
            ? new PageListNavigationResult(false, 0)
            : CreateItemNavigation(selectedItem);
    }

    public PageListNavigationResult CreateItemNavigation(object? item)
    {
        return item is IPageNavigationTarget target
            ? new PageListNavigationResult(true, target.PageIndex)
            : new PageListNavigationResult(false, 0);
    }
}

public interface IPageNavigationTarget
{
    int PageIndex { get; }
}

public readonly record struct PageNumberCommitResult(
    bool ShouldNavigate,
    int PageIndex);

public readonly record struct PageNumberInputSanitizeResult(
    bool Changed,
    string Text,
    int SelectionStart);

public readonly record struct PageListNavigationResult(
    bool ShouldNavigate,
    int PageIndex);
