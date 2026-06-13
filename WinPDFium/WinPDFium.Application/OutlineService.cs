using System.Collections.Generic;
using WinPDFium.Core;

namespace WinPDFium;

public sealed class OutlineService
{
    public IReadOnlyList<ReaderSidebarEntry> CreateOutlineItems(
        IReadOnlyList<PdfOutlineItem> outline,
        int pageCount)
    {
        var items = new List<ReaderSidebarEntry>();
        foreach (PdfOutlineItem item in outline)
        {
            items.Add(new ReaderSidebarEntry(item.Title, item.PageIndex, item.Level));
        }

        if (items.Count > 0)
        {
            return items;
        }

        for (int index = 0; index < pageCount; index++)
        {
            string title = index == 0
                ? "文档开始"
                : $"第 {index + 1} 页";
            items.Add(new ReaderSidebarEntry(title, index));
        }

        return items;
    }
}
