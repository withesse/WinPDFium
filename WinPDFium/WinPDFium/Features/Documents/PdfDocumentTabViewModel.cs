using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.UI.Xaml.Media;
using WinPDFium.Core;
using WinPDFium.Pdf;

namespace WinPDFium;

internal sealed class PdfDocumentTabViewModel : INotifyPropertyChanged, IDisposable
{
    private bool _isActive;
    private bool _isDarkTheme;

    public PdfDocumentTabViewModel(string title = "新建标签页", long? bitmapCacheMaxBytes = null)
    {
        Session = new DocumentSession
        {
            Title = title
        };
        BitmapCache = bitmapCacheMaxBytes is { } maxBytes
            ? new PdfPageBitmapCache(maxBytes)
            : new PdfPageBitmapCache();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public DocumentSession Session { get; }

    public ObservableCollection<PdfPageViewModel> Pages { get; } = new();

    public ObservableCollection<PdfSearchHitViewModel> SearchHits { get; } = new();

    public ObservableCollection<ReaderSidebarItem> OutlineItems { get; } = new();

    public List<ReaderSidebarItem> OutlineRootItems { get; } = new();

    // The outline entry the user last clicked; preferred for the active highlight when
    // several entries share the current page (so we never highlight more than one).
    public ReaderSidebarItem? SelectedOutlineItem { get; set; }

    public bool OutlineLoadAttempted { get; set; }

    public ObservableCollection<ReaderSidebarItem> BookmarkItems { get; } = new();

    public PdfPageBitmapCache BitmapCache { get; }

    public ICommand? ActivateCommand { get; set; }

    public ICommand? CloseCommand { get; set; }

    public int ActiveThumbnailPageIndex { get; set; } = -1;

    public string? FilePath
    {
        get => Session.FilePath;
        set => SetSessionField(Session.FilePath, value, next => Session.FilePath = next);
    }

    public string Title
    {
        get => Session.Title;
        set => SetSessionField(Session.Title, value, next => Session.Title = next);
    }

    public PdfiumEngine? Engine
    {
        get => Session.Engine;
        set
        {
            if (ReferenceEquals(Session.Engine, value))
            {
                return;
            }

            Session.Engine = value;
            OnPropertyChanged();
        }
    }

    public int PageIndex
    {
        get => Session.PageIndex;
        set => SetSessionField(Session.PageIndex, value, next => Session.PageIndex = next);
    }

    public int RotationDegrees
    {
        get => Session.RotationDegrees;
        set => SetSessionField(Session.RotationDegrees, value, next => Session.RotationDegrees = next);
    }

    public int ActiveSearchIndex
    {
        get => Session.ActiveSearchIndex;
        set => SetSessionField(Session.ActiveSearchIndex, value, next => Session.ActiveSearchIndex = next);
    }

    public double Zoom
    {
        get => Session.Zoom;
        set => SetSessionField(Session.Zoom, value, next => Session.Zoom = next);
    }

    public double HorizontalOffset
    {
        get => Session.HorizontalOffset;
        set => SetSessionField(Session.HorizontalOffset, value, next => Session.HorizontalOffset = next);
    }

    public double VerticalOffset
    {
        get => Session.VerticalOffset;
        set => SetSessionField(Session.VerticalOffset, value, next => Session.VerticalOffset = next);
    }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (Equals(_isActive, value))
            {
                return;
            }

            _isActive = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TabBackground));
            OnPropertyChanged(nameof(TabForeground));
            OnPropertyChanged(nameof(TabIconBrush));
            OnPropertyChanged(nameof(CloseButtonOpacity));
        }
    }

    public SolidColorBrush TabBackground => IsActive
        ? new(_isDarkTheme
            ? Windows.UI.Color.FromArgb(255, 43, 43, 45)
            : Windows.UI.Color.FromArgb(255, 255, 255, 255))
        : new(Windows.UI.Color.FromArgb(0, 0, 0, 0));

    public SolidColorBrush TabForeground => IsActive
        ? new(_isDarkTheme
            ? Windows.UI.Color.FromArgb(224, 255, 255, 255)
            : Windows.UI.Color.FromArgb(222, 0, 0, 0))
        : new(_isDarkTheme
            ? Windows.UI.Color.FromArgb(148, 255, 255, 255)
            : Windows.UI.Color.FromArgb(143, 0, 0, 0));

    public SolidColorBrush TabIconBrush => IsActive
        ? new(_isDarkTheme
            ? Windows.UI.Color.FromArgb(255, 96, 205, 255)
            : Windows.UI.Color.FromArgb(255, 0, 103, 192))
        : new(_isDarkTheme
            ? Windows.UI.Color.FromArgb(102, 255, 255, 255)
            : Windows.UI.Color.FromArgb(102, 0, 0, 0));

    public double CloseButtonOpacity => IsActive ? 1.0 : 0.0;

    public void SetTheme(bool isDarkTheme)
    {
        if (_isDarkTheme == isDarkTheme)
        {
            return;
        }

        _isDarkTheme = isDarkTheme;
        OnPropertyChanged(nameof(TabBackground));
        OnPropertyChanged(nameof(TabForeground));
        OnPropertyChanged(nameof(TabIconBrush));
    }

    public bool IsEmpty
    {
        get => Session.IsEmpty;
        set => SetSessionField(Session.IsEmpty, value, next => Session.IsEmpty = next);
    }

    public string SearchQuery
    {
        get => Session.SearchQuery;
        set => SetSessionField(Session.SearchQuery, value, next => Session.SearchQuery = next);
    }

    public IReadOnlyList<PdfSearchResult> SearchResults
    {
        get => Session.SearchResults;
        set => SetSessionField(Session.SearchResults, value, next => Session.SearchResults = next);
    }

    public string SelectedText
    {
        get => Session.SelectedText;
        set => SetSessionField(Session.SelectedText, value, next => Session.SelectedText = next);
    }

    public int SelectedTextPageIndex
    {
        get => Session.SelectedTextPageIndex;
        set => SetSessionField(Session.SelectedTextPageIndex, value, next => Session.SelectedTextPageIndex = next);
    }

    public void ClearDocument()
    {
        ReleasePageVisualCaches(clearThumbnails: true);
        Session.Reset();
        OnPropertyChanged(nameof(Engine));
        OnPropertyChanged(nameof(FilePath));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(PageIndex));
        OnPropertyChanged(nameof(RotationDegrees));
        OnPropertyChanged(nameof(ActiveSearchIndex));
        OnPropertyChanged(nameof(Zoom));
        OnPropertyChanged(nameof(HorizontalOffset));
        OnPropertyChanged(nameof(VerticalOffset));
        ActiveThumbnailPageIndex = -1;
        OnPropertyChanged(nameof(SearchResults));
        OnPropertyChanged(nameof(SearchQuery));
        OnPropertyChanged(nameof(SelectedText));
        OnPropertyChanged(nameof(SelectedTextPageIndex));
        Pages.Clear();
        SearchHits.Clear();
        ClearOutlineState();
        BookmarkItems.Clear();
        BitmapCache.Clear();
        OnPropertyChanged(nameof(IsEmpty));
    }

    public void Dispose()
    {
        ReleasePageVisualCaches(clearThumbnails: true);
        Session.Reset();
        ActiveThumbnailPageIndex = -1;
        Pages.Clear();
        SearchHits.Clear();
        ClearOutlineState();
        BookmarkItems.Clear();
        Session.Dispose();
        BitmapCache.Clear();
    }

    public void ReleaseOutlineVisualCache()
    {
        if (OutlineRootItems.Count == 0 && OutlineItems.Count == 0 && !OutlineLoadAttempted)
        {
            return;
        }

        ClearOutlineState();
    }

    private void ReleasePageVisualCaches(bool clearThumbnails)
    {
        BitmapCache.Clear();
        foreach (PdfPageViewModel page in Pages)
        {
            page.ClearVisualCache(clearThumbnails);
        }
    }

    private void ClearOutlineState()
    {
        OutlineRootItems.Clear();
        OutlineItems.Clear();
        OutlineLoadAttempted = false;
        SelectedOutlineItem = null;
    }

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return;
        }

        field = value;
        OnPropertyChanged(propertyName);
    }

    private void SetSessionField<T>(T current, T value, Action<T> assign, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(current, value))
        {
            return;
        }

        assign(value);
        OnPropertyChanged(propertyName);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
