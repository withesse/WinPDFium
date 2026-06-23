using System;
using System.Collections.ObjectModel;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed record ReaderSessionStateContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed class ReaderSessionStateController
{
    private readonly ObservableCollection<PdfDocumentTabViewModel> _tabs;
    private readonly ReaderSessionStateContext _context;

    public ReaderSessionStateController(
        ObservableCollection<PdfDocumentTabViewModel> tabs,
        ReaderSessionStateContext context)
    {
        _tabs = tabs;
        _context = context;
    }

    public bool IsActiveTab(PdfDocumentTabViewModel tab)
    {
        return ReferenceEquals(tab, _context.GetActiveTab());
    }

    public bool IsTabAlive(PdfDocumentTabViewModel tab)
    {
        return _tabs.Contains(tab);
    }

    public bool IsDocumentSessionAlive(PdfDocumentTabViewModel tab, PdfiumEngine engine)
    {
        return _tabs.Contains(tab) && ReferenceEquals(tab.Engine, engine);
    }

    public bool IsSearchSessionAlive(PdfDocumentTabViewModel tab, PdfiumEngine engine, string query)
    {
        return IsDocumentSessionAlive(tab, engine) &&
            string.Equals(tab.SearchQuery, query, StringComparison.Ordinal);
    }
}
