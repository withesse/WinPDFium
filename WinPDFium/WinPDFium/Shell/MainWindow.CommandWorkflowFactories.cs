using System;
using System.Threading;
using System.Threading.Tasks;

namespace WinPDFium
{
    public sealed partial class MainWindow
    {
        private ReaderCommandWorkflowController CreateCommandWorkflowController()
        {
            return new ReaderCommandWorkflowController(
                () => _commandBindingController,
                CreateReaderCommandActions());
        }

        private ReaderCommandActions CreateReaderCommandActions()
        {
            return new ReaderCommandActions(
                Open: _documentCommandWorkflowController.OpenDocumentsAsync,
                SaveAs: _documentCommandWorkflowController.SaveAsAsync,
                Print: _documentCommandWorkflowController.PrintAsync,
                PreviousPage: () => _pageNavigationController!.GoToPageAsync(_activeTab, _pageIndex - 1, scroll: true),
                NextPage: () => _pageNavigationController!.GoToPageAsync(_activeTab, _pageIndex + 1, scroll: true),
                ZoomIn: () => _readerViewportInteractionController!.SetZoomAsync(_zoom + 0.10),
                ZoomOut: () => _readerViewportInteractionController!.SetZoomAsync(_zoom - 0.10),
                FitWidth: () => _readerViewportInteractionController!.FitWidthAsync(),
                FitPage: () => _readerViewportInteractionController!.FitPageAsync(),
                RotateClockwise: () => _readerViewportInteractionController!.RotateClockwiseAsync(),
                SearchPrevious: () => _searchWorkflowController!.NavigateRelativeHitAsync(-1),
                SearchNext: () => _searchWorkflowController!.NavigateRelativeHitAsync(1),
                ClearSearch: () => _searchWorkflowController!.ClearSearchAsync(),
                AddBookmark: () =>
                {
                    _sidebarContentController!.AddBookmarkForCurrentPage(_activeTab);
                    return Task.CompletedTask;
                },
                ClearBookmarks: () =>
                {
                    _sidebarContentController!.ClearBookmarks(_activeTab, _sidebarTab);
                    return Task.CompletedTask;
                },
                CloseCurrentDocument: () =>
                {
                    _tabLifecycleController!.CloseTab(_activeTab);
                    return Task.CompletedTask;
                },
                ToggleSidebar: _sidebarToggleWorkflowController.ToggleAsync,
                CreateNewTab: () =>
                {
                    _tabCommandWorkflowController.CreateEmptyTab();
                    return Task.CompletedTask;
                },
                ToggleTheme: () => _chromeWorkflowController!.ToggleThemeAsync(),
                ShowMoreMenu: () =>
                {
                    _readerMoreMenuWorkflowController!.Show();
                    return Task.CompletedTask;
                },
                ShowThumbnailsSidebarTab: async () =>
                {
                    _sidebarChromeController!.SetTab(SidebarTabKeys.Thumbnails, _isDarkTheme);
                    _documentSurfaceController?.DetachOutlineItemsSource();
                    ReleaseHiddenOutlinePanelVisuals();
                    await EnsureThumbnailSidebarContentAsync(centerActivePage: true);
                },
                ShowOutlineSidebarTab: async () =>
                {
                    _sidebarChromeController!.SetTab(SidebarTabKeys.Outline, _isDarkTheme);
                    _thumbnailRenderController?.Cancel();
                    _documentSurfaceController?.DetachThumbnailItemsSource();
                    ReleaseHiddenThumbnailPanelVisuals();
                    _documentSurfaceController?.EnsureOutlineItemsSource(_activeTab.OutlineItems);
                    await EnsureOutlineSidebarContentAsync();
                },
                ShowBookmarksSidebarTab: () =>
                {
                    _sidebarChromeController!.SetTab(SidebarTabKeys.Bookmarks, _isDarkTheme);
                    _thumbnailRenderController?.Cancel();
                    _documentSurfaceController?.DetachThumbnailItemsSource();
                    ReleaseHiddenThumbnailPanelVisuals();
                    _documentSurfaceController?.DetachOutlineItemsSource();
                    ReleaseHiddenOutlinePanelVisuals();
                    return Task.CompletedTask;
                },
                ToggleHighlightTool: () =>
                {
                    _toolWorkflowController!.SetActiveTool(ReaderToolNames.Highlight);
                    return Task.CompletedTask;
                },
                ToggleCommentTool: () =>
                {
                    _toolWorkflowController!.SetActiveTool(ReaderToolNames.Comment);
                    return Task.CompletedTask;
                },
                ToggleInkTool: () =>
                {
                    _toolWorkflowController!.SetActiveTool(ReaderToolNames.Ink);
                    return Task.CompletedTask;
                },
                MinimizeWindow: () =>
                {
                    _windowPlatformService.Minimize(this);
                    return Task.CompletedTask;
                },
                ToggleMaximizeRestoreWindow: () =>
                {
                    _windowPlatformService.ToggleMaximizeRestore(this);
                    return Task.CompletedTask;
                },
                CloseWindow: () =>
                {
                    _windowPlatformService.Close(this);
                    return Task.CompletedTask;
                });
        }

        private ReaderKeyboardAcceleratorWorkflowController CreateKeyboardAcceleratorWorkflowController()
        {
            return new ReaderKeyboardAcceleratorWorkflowController(
                () => _keyboardAcceleratorController,
                CreateReaderKeyboardAcceleratorActions());
        }

        private ReaderKeyboardAcceleratorActions CreateReaderKeyboardAcceleratorActions()
        {
            return new ReaderKeyboardAcceleratorActions(
                CreateNewTab: () => ExecuteReaderCommand(commands => commands.CreateNewTabCommand),
                Open: () => ExecuteReaderCommand(commands => commands.OpenCommand),
                SaveAs: () => ExecuteReaderCommand(commands => commands.SaveAsCommand),
                Print: () => ExecuteReaderCommand(commands => commands.PrintCommand),
                FocusSearchBox: _keyboardCommandWorkflowController.FocusSearchBox,
                CopyText: _keyboardCommandWorkflowController.CopyText,
                UndoAnnotation: _keyboardCommandWorkflowController.UndoAnnotation,
                CloseCurrentDocument: () => ExecuteReaderCommand(commands => commands.CloseCurrentDocumentCommand),
                ActivateNextTab: () => _tabLifecycleController!.ActivateAdjacentTab(1),
                ActivatePreviousTab: () => _tabLifecycleController!.ActivateAdjacentTab(-1),
                ZoomIn: () => ExecuteReaderCommand(commands => commands.ZoomInCommand),
                ZoomOut: () => ExecuteReaderCommand(commands => commands.ZoomOutCommand),
                ResetZoom: () => _ = _readerViewportInteractionController!.SetZoomAsync(_zoomOptions.DefaultZoom),
                PreviousPage: () => ExecuteReaderCommand(commands => commands.PreviousPageCommand),
                NextPage: () => ExecuteReaderCommand(commands => commands.NextPageCommand),
                FirstPage: () => _ = _pageNavigationController!.GoToPageAsync(_activeTab, 0, scroll: true),
                LastPage: () => _ = _pageNavigationController!.GoToPageAsync(_activeTab, _pages.Count - 1, scroll: true),
                ToggleFullscreen: ToggleFullscreen,
                ClearTransientState: () =>
                {
                    if (_isFullscreen)
                    {
                        SetFullscreen(false);
                        return;
                    }

                    _keyboardCommandWorkflowController.ClearTransientState();
                });
        }

        private void ExecuteReaderCommand(Func<ReaderCommands, AsyncRelayCommand> getCommand)
        {
            if (_readerCommands is null)
            {
                return;
            }

            _ = getCommand(_readerCommands).ExecuteAsync();
        }

        private ReaderMoreMenuWorkflowController CreateMoreMenuWorkflowController()
        {
            return new ReaderMoreMenuWorkflowController(
                new ReaderMoreMenuController(_readerMenuStateService, _annotationService),
                () => _activeTab,
                () => _tabs.Count,
                () => _activeTool,
                flyout => _moreMenuSurfaceController?.ShowMoreMenu(flyout),
                CreateReaderMoreMenuActions());
        }

        private ReaderMoreMenuActions CreateReaderMoreMenuActions()
        {
            return new ReaderMoreMenuActions(
                CreateNewTab: _tabCommandWorkflowController.CreateEmptyTab,
                Open: () => _readerCommands?.OpenCommand.ExecuteAsync() ?? Task.CompletedTask,
                GetRecentFiles: () => _recentFilesStore.Load(),
                OpenRecent: OpenDocumentAsync,
                ResetZoom: () => _readerViewportInteractionController!.SetZoomAsync(_zoomOptions.DefaultZoom),
                FitWidth: () => _readerViewportInteractionController!.FitWidthAsync(),
                FitPage: () => _readerViewportInteractionController!.FitPageAsync(),
                RotateClockwise: () => _readerViewportInteractionController!.RotateClockwiseAsync(),
                CopySelectedText: () => _annotationWorkflowController!.CopySelectedTextAsync(),
                CopyCurrentPageText: () => _annotationWorkflowController!.CopyCurrentPageTextAsync(),
                SetActiveTool: tool => _toolWorkflowController!.SetActiveTool(tool),
                UndoCurrentPageAnnotation: () => _annotationWorkflowController!.UndoCurrentPageAnnotation(),
                ClearCurrentPageAnnotations: () => _annotationWorkflowController!.ClearCurrentPageAnnotations(),
                ClearAllAnnotations: () => _annotationWorkflowController!.ClearAllAnnotations(),
                AddBookmark: () => _readerCommands?.AddBookmarkCommand.ExecuteAsync() ?? Task.CompletedTask,
                ClearBookmarks: () => _readerCommands?.ClearBookmarksCommand.ExecuteAsync() ?? Task.CompletedTask,
                GetColorMode: () => _pageColorMode,
                SetColorMode: SetPageColorModeAsync,
                GetViewMode: () => _pageViewMode,
                SetViewMode: SetPageViewModeAsync,
                ShowDocumentProperties: ShowDocumentPropertiesAsync,
                CloseCurrentDocument: () => _readerCommands?.CloseCurrentDocumentCommand.ExecuteAsync() ?? Task.CompletedTask);
        }

        private async Task<bool> TryFollowLinkAsync(int pageIndex, double pdfX, double pdfY)
        {
            PdfDocumentTabViewModel tab = _activeTab;
            WinPDFium.Pdf.PdfiumEngine? engine = tab.Engine;
            if (engine is null)
            {
                return false;
            }

            WinPDFium.Core.PdfLinkTarget? target;
            try
            {
                target = await engine.GetLinkAtPointAsync(pageIndex, pdfX, pdfY);
            }
            catch (System.Exception)
            {
                return false;
            }

            if (target is null)
            {
                return false;
            }

            if (target.IsInternal && _pageNavigationController is not null)
            {
                await _pageNavigationController.GoToPageAsync(tab, target.PageIndex!.Value, scroll: true);
                return true;
            }

            if (target.IsUri && _readerDialogController is not null)
            {
                return await _readerDialogController.ConfirmAndOpenUriAsync(target.Uri!);
            }

            return false;
        }

        private async Task SetPageColorModeAsync(PageColorMode mode)
        {
            if (_pageColorMode == mode)
            {
                return;
            }

            _pageColorMode = mode;
            if (_readerViewportInteractionController is not null)
            {
                await _readerViewportInteractionController.RerenderCurrentAsync();
            }
        }

        private async Task SetPageViewModeAsync(PageViewMode mode)
        {
            if (_pageViewMode == mode)
            {
                return;
            }

            _pageViewMode = mode;
            DocumentCanvas.SetPageColumns(PageRowLayoutPlanner.ColumnsFor(mode));
            // Rebuild the virtualized window with the new row geometry, then re-render and re-anchor
            // on the current page so layout/scroll stay consistent.
            _pageLayoutWorkflowController!.UpdateVisiblePageWindow(_pageIndex, force: true);
            if (_readerViewportInteractionController is not null)
            {
                await _readerViewportInteractionController.RerenderCurrentAsync();
            }
        }

        private async Task ShowDocumentPropertiesAsync()
        {
            PdfDocumentTabViewModel tab = _activeTab;
            WinPDFium.Pdf.PdfiumEngine? engine = tab.Engine;
            if (engine is null || _readerDialogController is null)
            {
                return;
            }

            try
            {
                WinPDFium.Core.PdfDocumentInfo info = await engine.GetDocumentInfoAsync();
                long? size = TryGetFileSizeBytes(tab.FilePath);
                await _readerDialogController.ShowDocumentPropertiesAsync(info, tab.FilePath, size);
            }
            catch (System.Exception ex)
            {
                await _readerDialogController.ShowErrorAsync("无法读取文档属性", ex.Message);
            }
        }

        private async Task EnsureThumbnailSidebarContentAsync(bool centerActivePage)
        {
            if (!_sidebarOpen)
            {
                return;
            }

            _documentSurfaceController?.EnsureThumbnailItemsSource(_activeTab.Pages);
            if (centerActivePage)
            {
                _thumbnailWorkflowController!.ScrollActivePageToCenter();
            }
            else
            {
                _thumbnailWorkflowController!.StartRendering();
            }

            await Task.CompletedTask;
        }

        private async Task EnsureOutlineSidebarContentAsync()
        {
            PdfDocumentTabViewModel tab = _activeTab;
            WinPDFium.Pdf.PdfiumEngine? engine = tab.Engine;
            if (!_sidebarOpen || engine is null || tab.Pages.Count == 0)
            {
                return;
            }

            if (tab.OutlineItems.Count > 0)
            {
                StatusToolText = "大纲已加载";
                return;
            }

            if (tab.OutlineLoadAttempted)
            {
                tab.ReleaseOutlineVisualCache();
            }

            CancellationToken cancellationToken = _documentBackgroundCancellation?.Token ?? CancellationToken.None;
            try
            {
                StatusToolText = "正在加载大纲...";
                await _sidebarContentController!.BuildOutlineItemsAsync(tab, engine, cancellationToken);
                if (ReferenceEquals(tab, _activeTab))
                {
                    StatusToolText = "大纲已加载";
                }
            }
            catch (OperationCanceledException)
            {
                if (ReferenceEquals(tab, _activeTab) && tab.OutlineItems.Count > 0)
                {
                    StatusToolText = "大纲已加载";
                }
            }
            catch (ObjectDisposedException)
            {
                if (ReferenceEquals(tab, _activeTab) && tab.OutlineItems.Count > 0)
                {
                    StatusToolText = "大纲已加载";
                }
            }
            catch
            {
                if (ReferenceEquals(tab, _activeTab))
                {
                    StatusToolText = "大纲加载失败";
                }
            }
        }

        private static long? TryGetFileSizeBytes(string? filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return null;
            }

            try
            {
                var info = new System.IO.FileInfo(filePath);
                return info.Exists ? info.Length : null;
            }
            catch
            {
                return null;
            }
        }

        private ReaderTabCommandWorkflowController CreateTabCommandWorkflowController()
        {
            return new ReaderTabCommandWorkflowController(
                _readerStatusTextService,
                new ReaderTabCommandActions(
                    ActivateTab: tab => _tabActivationWorkflowController!.ActivateTab(tab),
                    ApplyStatusText: text => StatusToolText = text));
        }

        private ReaderDocumentCommandWorkflowController CreateDocumentCommandWorkflowController()
        {
            return new ReaderDocumentCommandWorkflowController(
                _filePickerService,
                _windowPlatformService,
                new ReaderDocumentCommandContext(
                    GetWindow: () => this,
                    GetActiveTab: () => _activeTab,
                    GetCurrentFilePath: () => _currentFilePath,
                    GetRotationDegrees: () => _rotationDegrees),
                new ReaderDocumentCommandProviders(
                    GetSaveCopyController: () => _saveCopyController,
                    GetReaderPrintController: () => _readerPrintController),
                new ReaderDocumentCommandActions(
                    OpenDocumentAsync: OpenDocumentAsync));
        }

        private ReaderKeyboardCommandWorkflowController CreateKeyboardCommandWorkflowController()
        {
            return new ReaderKeyboardCommandWorkflowController(
                new ReaderKeyboardCommandContext(
                    GetActiveTool: () => _activeTool,
                    GetSelectedText: () => _selectedText),
                new ReaderKeyboardCommandSurfaces(
                    GetSearchSurfaceController: () => _searchSurfaceController,
                    GetFocusController: () => _focusController),
                new ReaderKeyboardCommandProviders(
                    GetTransientStateController: () => _transientStateController!,
                    GetAnnotationWorkflowController: () => _annotationWorkflowController));
        }

        private ReaderCommandStateController CreateCommandStateController()
        {
            return new ReaderCommandStateController(
                new ReaderCommandStateService(),
                _zoomOptions);
        }

        private ReaderToolCommandController CreateToolCommandController()
        {
            return new ReaderToolCommandController(
                new ReaderToolStateService(),
                _textSelectionOverlayService);
        }

        private ReaderToolWorkflowController CreateToolWorkflowController()
        {
            return new ReaderToolWorkflowController(
                _toolCommandController,
                new ReaderToolWorkflowContext(
                    GetActiveTab: () => _activeTab,
                    GetActiveTool: () => _activeTool,
                    IsDarkTheme: () => _isDarkTheme),
                new ReaderToolWorkflowSurfaces(
                    GetToolSurfaceController: () => _toolSurfaceController),
                new ReaderToolWorkflowActions(
                    SetActiveTool: value => _activeTool = value,
                    UpdateDocumentUi: () => _documentUiController!.Update(_activeTab, _activeTool, deferHeavyChrome: false)));
        }

        private ReaderTransientStateController CreateTransientStateController()
        {
            return new ReaderTransientStateController(
                new ReaderTransientStateService(),
                _readerStatusTextService,
                new ReaderTransientStateActions(
                    ClearActiveTool: () => _toolWorkflowController.SetActiveTool(null),
                    ClearTextSelection: () => _pageInteractionController!.ClearTextSelection(_activeTab),
                    SetStatusToolText: text => StatusToolText = text,
                    SetIsUpdatingUi: value => _isUpdatingUi = value,
                    ApplySearchQuery: query => _searchSurfaceController?.ApplySearchQuery(query),
                    RunSearchAsync: query => _searchWorkflowController!.RunSearchAsync(query)));
        }
    }
}
