using System;
using System.Collections.ObjectModel;

namespace WinPDFium;

internal sealed record ReaderTabLifecycleContext(
    Func<PdfDocumentTabViewModel> GetActiveTab);

internal sealed record ReaderTabLifecycleActions(
    Action<PdfDocumentTabViewModel> ActivateTab,
    Action CaptureActiveTabScrollPosition,
    Action CancelAllWork,
    Func<PdfDocumentTabViewModel, bool> SaveDocumentState,
    Action UpdateCommandState);

internal sealed class ReaderTabLifecycleController
{
    private readonly ObservableCollection<PdfDocumentTabViewModel> _tabs;
    private readonly ReaderTabLifecycleContext _context;
    private readonly ReaderTabLifecycleActions _actions;

    public ReaderTabLifecycleController(
        ObservableCollection<PdfDocumentTabViewModel> tabs,
        ReaderTabLifecycleContext context,
        ReaderTabLifecycleActions actions)
    {
        _tabs = tabs;
        _context = context;
        _actions = actions;
    }

    public void ConfigureTabCommands(PdfDocumentTabViewModel tab)
    {
        tab.ActivateCommand ??= new RelayCommand(() => _actions.ActivateTab(tab));
        tab.CloseCommand ??= new RelayCommand(() => CloseTab(tab));
    }

    public void PrepareActivation(PdfDocumentTabViewModel tab)
    {
        ConfigureTabCommands(tab);
        if (!_tabs.Contains(tab))
        {
            _tabs.Add(tab);
        }
    }

    public void ApplyActiveFlags(PdfDocumentTabViewModel activeTab)
    {
        foreach (PdfDocumentTabViewModel candidate in _tabs)
        {
            candidate.IsActive = ReferenceEquals(candidate, activeTab);
        }
    }

    public void CloseTab(PdfDocumentTabViewModel tab)
    {
        int index = _tabs.IndexOf(tab);
        if (index < 0)
        {
            return;
        }

        bool wasActive = ReferenceEquals(tab, _context.GetActiveTab());
        if (wasActive)
        {
            _actions.CaptureActiveTabScrollPosition();
            _actions.CancelAllWork();
        }

        _actions.SaveDocumentState(tab);
        _tabs.Remove(tab);
        tab.Dispose();

        if (_tabs.Count == 0)
        {
            var emptyTab = new PdfDocumentTabViewModel();
            ConfigureTabCommands(emptyTab);
            _tabs.Add(emptyTab);
        }

        if (wasActive)
        {
            int nextIndex = Math.Clamp(index, 0, _tabs.Count - 1);
            _actions.ActivateTab(_tabs[nextIndex]);
        }
        else
        {
            _actions.UpdateCommandState();
        }
    }

    public void ActivateAdjacentTab(int delta)
    {
        if (_tabs.Count == 0)
        {
            return;
        }

        int currentIndex = Math.Max(0, _tabs.IndexOf(_context.GetActiveTab()));
        int nextIndex = (currentIndex + delta + _tabs.Count) % _tabs.Count;
        _actions.ActivateTab(_tabs[nextIndex]);
    }
}
