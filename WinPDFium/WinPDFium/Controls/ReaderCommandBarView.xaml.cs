using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace WinPDFium.Controls;

public sealed partial class ReaderCommandBarView : UserControl
{
    public ReaderCommandBarView()
    {
        InitializeComponent();
    }

    public event SizeChangedEventHandler? CommandBarSizeChanged;

    public double CommandBarWidth => CommandBarGrid.ActualWidth;

    public StackPanel PrimaryCommandPanel => PrimaryCommandPanelElement;

    public Button OpenButton => OpenButtonElement;

    public TextBlock OpenButtonLabel => OpenButtonLabelElement;

    public Button PrintButton => PrintButtonElement;

    public Button SaveAsButton => SaveAsButtonElement;

    public Button ToggleSidebarButton => ToggleSidebarButtonElement;

    public Button PreviousButton => PreviousButtonElement;

    public TextBox PageNumberBox => PageNumberBoxElement;

    public TextBlock PageCountText => PageCountTextElement;

    public Button NextButton => NextButtonElement;

    public Button ZoomOutButton => ZoomOutButtonElement;

    public TextBlock ZoomText => ZoomTextElement;

    public Button ZoomInButton => ZoomInButtonElement;

    public Button FitWidthButton => FitWidthButtonElement;

    public Button FitPageButton => FitPageButtonElement;

    public Button RotateButton => RotateButtonElement;

    public ToggleButton PanToolButton => PanToolButtonElement;

    public ToggleButton SelectToolButton => SelectToolButtonElement;

    public ToggleButton PenToolButton => PenToolButtonElement;

    public UIElement ToolGroupDivider => ToolGroupDividerElement;

    public StackPanel ToolGroupPanel => ToolGroupPanelElement;

    public SearchBoxView SearchBox => SearchBoxElement;

    public Button ThemeButton => ThemeButtonElement;

    public FontIcon ThemeButtonIcon => ThemeButtonIconElement;

    public Button MoreButton => MoreButtonElement;

    public ProgressRing LoadingRing => LoadingRingElement;

    private void CommandBarGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        CommandBarSizeChanged?.Invoke(this, e);
    }
}
