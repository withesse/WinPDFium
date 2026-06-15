using System.Collections.ObjectModel;
using WinPDFium.Core;
using WinPDFium.Imaging;
using WinPDFium.Platform;
using WinPDFium.Pdf;

namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private readonly ObservableCollection<PdfDocumentTabViewModel> _tabs = new();
        private readonly PdfRenderOptions _renderOptions = PdfRenderOptions.Default;
        private readonly ReaderPageLayoutOptions _pageLayoutOptions = ReaderPageLayoutOptions.Default;
        private readonly ReaderZoomOptions _zoomOptions = ReaderZoomOptions.Default;
        private readonly ReaderWindowFrameOptions _windowFrameOptions = ReaderWindowFrameOptions.Default;
        private readonly SearchUiOptions _searchUiOptions = SearchUiOptions.Default;
        private readonly ReaderSidebarOptions _sidebarOptions = ReaderSidebarOptions.Default;
        private readonly OverlayScrollbarOptions _overlayScrollbarOptions = OverlayScrollbarOptions.Default;
        private readonly ReaderPrintOptions _printOptions = ReaderPrintOptions.Default;
        private readonly PdfPageWorkPlanner _pageWorkPlanner = new();
        private readonly IDocumentStateStore _documentStateStore = new PdfDocumentStateStore();
        private readonly RecentFilesStore _recentFilesStore = new();
        private readonly SearchMatchOptions _searchMatchOptions = new();
        private readonly PdfMemoryPressurePolicy _memoryPressurePolicy = new();
        private readonly ThumbnailRenderDelayPolicy _thumbnailRenderDelayPolicy = new();
        private readonly DocumentOpenService _documentOpenService = new();
        private readonly DocumentBackgroundWorkController _documentBackgroundWorkController = new();
        private readonly ThumbnailService _thumbnailService = new();
        private readonly ReaderStatusTextService _readerStatusTextService = new();
        private readonly ReaderMenuStateService _readerMenuStateService = new();
        private readonly ClipboardService _clipboardService = new();
        private readonly DialogService _dialogService = new();
        private readonly FilePickerService _filePickerService = new();
        private readonly WindowPlatformService _windowPlatformService = new();
        private readonly ToolbarLayoutPlanner _toolbarLayoutPlanner = new();
        private readonly ReaderWindowFramePlanner _readerWindowFramePlanner = new();
        private readonly ReaderZoomSliderPlanner _readerZoomSliderPlanner = new();
        private readonly ReaderFitZoomPlanner _readerFitZoomPlanner = new();
    }
}
