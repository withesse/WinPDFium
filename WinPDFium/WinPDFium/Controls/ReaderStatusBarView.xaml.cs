using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace WinPDFium.Controls;

public sealed partial class ReaderStatusBarView : UserControl
{
    public static readonly DependencyProperty StatusPagePrefixTextProperty =
        RegisterString(nameof(StatusPagePrefixText), "第 ");

    public static readonly DependencyProperty StatusPageNumberTextProperty =
        RegisterString(nameof(StatusPageNumberText), "1");

    public static readonly DependencyProperty StatusPageTotalTextProperty =
        RegisterString(nameof(StatusPageTotalText), " 页 · 共 8 页");

    public static readonly DependencyProperty StatusDocumentTextProperty =
        RegisterString(nameof(StatusDocumentText), "未打开文档");

    public static readonly DependencyProperty StatusRotationTextProperty =
        RegisterString(nameof(StatusRotationText), "0°");

    public static readonly DependencyProperty StatusToolTextProperty =
        RegisterString(nameof(StatusToolText), "已就绪");

    public static readonly DependencyProperty StatusZoomTextProperty =
        RegisterString(nameof(StatusZoomText), "100%");

    public static readonly DependencyProperty ZoomSliderValueProperty =
        DependencyProperty.Register(
            nameof(ZoomSliderValue),
            typeof(double),
            typeof(ReaderStatusBarView),
            new PropertyMetadata(100.0));

    public static readonly DependencyProperty CanZoomOutProperty =
        RegisterBoolean(nameof(CanZoomOut));

    public static readonly DependencyProperty CanZoomInProperty =
        RegisterBoolean(nameof(CanZoomIn));

    public static readonly DependencyProperty CanUseZoomSliderProperty =
        RegisterBoolean(nameof(CanUseZoomSlider));

    public static readonly DependencyProperty ZoomOutCommandProperty =
        RegisterCommand(nameof(ZoomOutCommand));

    public static readonly DependencyProperty ZoomInCommandProperty =
        RegisterCommand(nameof(ZoomInCommand));

    public ReaderStatusBarView()
    {
        InitializeComponent();
    }

    public event RangeBaseValueChangedEventHandler? ZoomSliderValueChanged;

    public string StatusPagePrefixText
    {
        get => (string)GetValue(StatusPagePrefixTextProperty);
        set => SetValue(StatusPagePrefixTextProperty, value);
    }

    public string StatusPageNumberText
    {
        get => (string)GetValue(StatusPageNumberTextProperty);
        set => SetValue(StatusPageNumberTextProperty, value);
    }

    public string StatusPageTotalText
    {
        get => (string)GetValue(StatusPageTotalTextProperty);
        set => SetValue(StatusPageTotalTextProperty, value);
    }

    public string StatusDocumentText
    {
        get => (string)GetValue(StatusDocumentTextProperty);
        set => SetValue(StatusDocumentTextProperty, value);
    }

    public string StatusRotationText
    {
        get => (string)GetValue(StatusRotationTextProperty);
        set => SetValue(StatusRotationTextProperty, value);
    }

    public string StatusToolText
    {
        get => (string)GetValue(StatusToolTextProperty);
        set => SetValue(StatusToolTextProperty, value);
    }

    public string StatusZoomText
    {
        get => (string)GetValue(StatusZoomTextProperty);
        set => SetValue(StatusZoomTextProperty, value);
    }

    public double ZoomSliderValue
    {
        get => (double)GetValue(ZoomSliderValueProperty);
        set => SetValue(ZoomSliderValueProperty, value);
    }

    public bool CanZoomOut
    {
        get => (bool)GetValue(CanZoomOutProperty);
        set => SetValue(CanZoomOutProperty, value);
    }

    public bool CanZoomIn
    {
        get => (bool)GetValue(CanZoomInProperty);
        set => SetValue(CanZoomInProperty, value);
    }

    public bool CanUseZoomSlider
    {
        get => (bool)GetValue(CanUseZoomSliderProperty);
        set => SetValue(CanUseZoomSliderProperty, value);
    }

    public ICommand? ZoomOutCommand
    {
        get => (ICommand?)GetValue(ZoomOutCommandProperty);
        set => SetValue(ZoomOutCommandProperty, value);
    }

    public ICommand? ZoomInCommand
    {
        get => (ICommand?)GetValue(ZoomInCommandProperty);
        set => SetValue(ZoomInCommandProperty, value);
    }

    private static DependencyProperty RegisterString(string propertyName, string defaultValue)
    {
        return DependencyProperty.Register(
            propertyName,
            typeof(string),
            typeof(ReaderStatusBarView),
            new PropertyMetadata(defaultValue));
    }

    private static DependencyProperty RegisterBoolean(string propertyName)
    {
        return DependencyProperty.Register(
            propertyName,
            typeof(bool),
            typeof(ReaderStatusBarView),
            new PropertyMetadata(false));
    }

    private static DependencyProperty RegisterCommand(string propertyName)
    {
        return DependencyProperty.Register(
            propertyName,
            typeof(ICommand),
            typeof(ReaderStatusBarView),
            new PropertyMetadata(null));
    }

    private void StatusZoomSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        ZoomSliderValueChanged?.Invoke(this, e);
    }
}
