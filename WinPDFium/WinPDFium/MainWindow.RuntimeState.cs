using System.Collections.ObjectModel;
using System.Threading;
using WinPDFium.Pdf;

namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private CancellationTokenSource? _documentBackgroundCancellation;
        private bool _isRendering;
        private bool _isLoadingDocument;
        private bool _isUpdatingUi;
        private bool _isUpdatingFromScroll;
        private bool _sidebarOpen = true;
        private bool _isDarkTheme;
        private PageColorMode _pageColorMode = PageColorMode.Normal;
        private PageViewMode _pageViewMode = PageViewMode.Continuous;
        private string _sidebarTab = SidebarTabKeys.Thumbnails;
        private string? _activeTool;
        private readonly ReaderPageGestureState _pageGestureState = new();
        private PdfDocumentTabViewModel _activeTab = new();
        private ObservableCollection<PdfPageViewModel> _pages => _activeTab.Pages;
        private PdfiumEngine? _engine { get => _activeTab.Engine; set => _activeTab.Engine = value; }
        private string? _currentFilePath { get => _activeTab.FilePath; set => _activeTab.FilePath = value; }
        private int _pageIndex { get => _activeTab.PageIndex; set => _activeTab.PageIndex = value; }
        private int _rotationDegrees { get => _activeTab.RotationDegrees; set => _activeTab.RotationDegrees = value; }
        private string _selectedText { get => _activeTab.SelectedText; set => _activeTab.SelectedText = value; }
        private double _zoom { get => _activeTab.Zoom; set => _activeTab.Zoom = value; }
        private string StatusToolText { set => _documentStatusSurfaceController?.ApplyStatusToolText(value); }
        private string SearchStatusText { set => _searchSurfaceController?.ApplySearchStatusText(value); }
    }
}
