namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private ReaderClipboardController CreateClipboardController()
        {
            return new ReaderClipboardController(_clipboardService, _readerStatusTextService);
        }

        private ReaderAnnotationCommandController CreateAnnotationCommandController()
        {
            return new ReaderAnnotationCommandController(_annotationService, _readerStatusTextService);
        }

        private ReaderAnnotationWorkflowController CreateAnnotationWorkflowController()
        {
            return new ReaderAnnotationWorkflowController(
                _readerAnnotationCommandController,
                _readerClipboardController,
                _readerDialogController,
                new ReaderAnnotationWorkflowContext(
                    GetActiveTab: () => _activeTab,
                    GetActiveTool: () => _activeTool),
                new ReaderAnnotationWorkflowActions(
                    SetStatusToolText: text => StatusToolText = text,
                    SaveDocumentState: tab => _documentStateWorkflowController!.Save(tab),
                    ShowErrorAsync: (title, message) => _readerDialogController!.ShowErrorAsync(title, message)));
        }
    }
}
