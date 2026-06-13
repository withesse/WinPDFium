using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium.Controls;

public sealed partial class ReaderTitleBarView : UserControl
{
    public static readonly DependencyProperty DocumentTabsSourceProperty =
        DependencyProperty.Register(
            nameof(DocumentTabsSource),
            typeof(object),
            typeof(ReaderTitleBarView),
            new PropertyMetadata(null));

    public static readonly DependencyProperty NewTabCommandProperty =
        RegisterCommand(nameof(NewTabCommand));

    public static readonly DependencyProperty MinimizeCommandProperty =
        RegisterCommand(nameof(MinimizeCommand));

    public static readonly DependencyProperty MaximizeRestoreCommandProperty =
        RegisterCommand(nameof(MaximizeRestoreCommand));

    public static readonly DependencyProperty CloseCommandProperty =
        RegisterCommand(nameof(CloseCommand));

    public ReaderTitleBarView()
    {
        InitializeComponent();
    }

    public UIElement TitleBarDragRegion => DragRegion;

    public object? DocumentTabsSource
    {
        get => GetValue(DocumentTabsSourceProperty);
        set => SetValue(DocumentTabsSourceProperty, value);
    }

    public ICommand? NewTabCommand
    {
        get => (ICommand?)GetValue(NewTabCommandProperty);
        set => SetValue(NewTabCommandProperty, value);
    }

    public ICommand? MinimizeCommand
    {
        get => (ICommand?)GetValue(MinimizeCommandProperty);
        set => SetValue(MinimizeCommandProperty, value);
    }

    public ICommand? MaximizeRestoreCommand
    {
        get => (ICommand?)GetValue(MaximizeRestoreCommandProperty);
        set => SetValue(MaximizeRestoreCommandProperty, value);
    }

    public ICommand? CloseCommand
    {
        get => (ICommand?)GetValue(CloseCommandProperty);
        set => SetValue(CloseCommandProperty, value);
    }

    private static DependencyProperty RegisterCommand(string propertyName)
    {
        return DependencyProperty.Register(
            propertyName,
            typeof(ICommand),
            typeof(ReaderTitleBarView),
            new PropertyMetadata(null));
    }
}
