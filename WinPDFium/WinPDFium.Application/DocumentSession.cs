using System;
using System.Collections.Generic;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

public sealed class DocumentSession : IDisposable
{
    private PdfiumEngine? _engine;

    public Guid Id { get; } = Guid.NewGuid();

    public string? FilePath { get; set; }

    public string Title { get; set; } = "新建标签页";

    public PdfiumEngine? Engine
    {
        get => _engine;
        set
        {
            if (ReferenceEquals(_engine, value))
            {
                return;
            }

            _engine?.Dispose();
            _engine = value;
        }
    }

    public int PageIndex { get; set; }

    public int RotationDegrees { get; set; }

    public int ActiveSearchIndex { get; set; } = -1;

    public double Zoom { get; set; } = 1.0;

    public double HorizontalOffset { get; set; }

    public double VerticalOffset { get; set; }

    public bool IsEmpty { get; set; } = true;

    public string SearchQuery { get; set; } = string.Empty;

    public IReadOnlyList<PdfSearchResult> SearchResults { get; set; } = Array.Empty<PdfSearchResult>();

    public string SelectedText { get; set; } = string.Empty;

    public int SelectedTextPageIndex { get; set; } = -1;

    public void Reset()
    {
        Engine = null;
        FilePath = null;
        Title = "新建标签页";
        PageIndex = 0;
        RotationDegrees = 0;
        ActiveSearchIndex = -1;
        Zoom = 1.0;
        HorizontalOffset = 0;
        VerticalOffset = 0;
        IsEmpty = true;
        SearchQuery = string.Empty;
        SearchResults = Array.Empty<PdfSearchResult>();
        SelectedText = string.Empty;
        SelectedTextPageIndex = -1;
    }

    public void Dispose()
    {
        _engine?.Dispose();
        _engine = null;
    }
}
