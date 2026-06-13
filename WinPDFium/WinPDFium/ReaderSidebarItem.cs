using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace WinPDFium;

internal sealed class ReaderSidebarItem : INotifyPropertyChanged, IPageNavigationTarget, IReaderSidebarEntry
{
    private bool _isActive;
    private bool _isDarkTheme;
    private bool _isExpanded = true;
    private bool _rowVisible = true;

    public ReaderSidebarItem(string title, int pageIndex, int level = 0, string? summary = null)
    {
        Title = title;
        PageIndex = pageIndex;
        Level = level;
        PageLabel = $"第 {pageIndex + 1} 页";
        Summary = summary ?? PageLabel;
        Indent = 12 + level * 18;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Title { get; }

    public ICommand? DeleteCommand { get; set; }

    public int PageIndex { get; }

    public int Level { get; }

    public double Indent { get; }

    public object Padding => ReaderSidebarItemVisualFactory.CreatePadding(Indent);

    public object OutlineChevronVisibility => ReaderSidebarItemVisualFactory.CreateOutlineChevronVisibility(Level);

    // Outline tree structure (bookmarks leave these at defaults: no children, always visible).
    public List<ReaderSidebarItem> Children { get; } = new();

    public ReaderSidebarItem? Parent { get; set; }

    public bool HasChildren => Children.Count > 0;

    public ICommand? ToggleExpandCommand { get; set; }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value)
            {
                return;
            }

            _isExpanded = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ToggleGlyph));
        }
    }

    public bool RowVisible
    {
        get => _rowVisible;
        set
        {
            if (_rowVisible == value)
            {
                return;
            }

            _rowVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RowVisibility));
        }
    }

    public object RowVisibility => ReaderSidebarItemVisualFactory.CreateVisibility(RowVisible);

    public object ToggleVisibility => ReaderSidebarItemVisualFactory.CreateVisibility(HasChildren);

    // Segoe Fluent: ChevronDown when expanded, ChevronRight when collapsed.
    public string ToggleGlyph => ((char)(IsExpanded ? 0xE70D : 0xE76C)).ToString();

    public string PageLabel { get; }

    public string Summary { get; }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value)
            {
                return;
            }

            _isActive = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ItemBackground));
            OnPropertyChanged(nameof(ItemForeground));
            OnPropertyChanged(nameof(PageForeground));
            OnPropertyChanged(nameof(TitleFontWeight));
        }
    }

    public object ItemBackground => ReaderSidebarItemVisualFactory.CreateItemBackground(IsActive, _isDarkTheme);

    public object ItemForeground => ReaderSidebarItemVisualFactory.CreateItemForeground(IsActive, _isDarkTheme);

    public object PageForeground => ReaderSidebarItemVisualFactory.CreatePageForeground(IsActive, _isDarkTheme);

    public string TitleFontWeight => IsActive ? "SemiBold" : "Normal";

    public void SetTheme(bool isDarkTheme)
    {
        if (_isDarkTheme == isDarkTheme)
        {
            return;
        }

        _isDarkTheme = isDarkTheme;
        OnPropertyChanged(nameof(ItemBackground));
        OnPropertyChanged(nameof(ItemForeground));
        OnPropertyChanged(nameof(PageForeground));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
