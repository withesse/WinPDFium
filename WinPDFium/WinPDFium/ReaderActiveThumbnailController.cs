using System;

namespace WinPDFium;

internal sealed class ReaderActiveThumbnailController
{
    /// <summary>Updates which thumbnail is highlighted. Returns true if the active page index changed.</summary>
    public bool Update(PdfDocumentTabViewModel tab)
    {
        int nextIndex = tab.Pages.Count == 0 ? -1 : Math.Clamp(tab.PageIndex, 0, tab.Pages.Count - 1);
        int previousIndex = tab.ActiveThumbnailPageIndex;
        if (previousIndex == nextIndex &&
            nextIndex >= 0 &&
            tab.Pages[nextIndex].IsActive)
        {
            return false;
        }

        if (previousIndex >= 0 && previousIndex < tab.Pages.Count)
        {
            tab.Pages[previousIndex].IsActive = false;
        }

        if (nextIndex >= 0)
        {
            tab.Pages[nextIndex].IsActive = true;
        }

        tab.ActiveThumbnailPageIndex = nextIndex;
        return previousIndex != nextIndex;
    }
}
