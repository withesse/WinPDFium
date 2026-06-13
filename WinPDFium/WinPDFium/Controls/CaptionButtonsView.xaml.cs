using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinPDFium.Controls;

public sealed partial class CaptionButtonsView : UserControl
{
    public static readonly DependencyProperty MinimizeCommandProperty =
        DependencyProperty.Register(
            nameof(MinimizeCommand),
            typeof(ICommand),
            typeof(CaptionButtonsView),
            new PropertyMetadata(null));

    public static readonly DependencyProperty MaximizeRestoreCommandProperty =
        DependencyProperty.Register(
            nameof(MaximizeRestoreCommand),
            typeof(ICommand),
            typeof(CaptionButtonsView),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CloseCommandProperty =
        DependencyProperty.Register(
            nameof(CloseCommand),
            typeof(ICommand),
            typeof(CaptionButtonsView),
            new PropertyMetadata(null));

    public CaptionButtonsView()
    {
        InitializeComponent();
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
}
