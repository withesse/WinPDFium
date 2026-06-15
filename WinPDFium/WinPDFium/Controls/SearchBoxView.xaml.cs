using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace WinPDFium.Controls;

public sealed partial class SearchBoxView : UserControl
{
    public static readonly DependencyProperty QueryTextProperty =
        DependencyProperty.Register(
            nameof(QueryText),
            typeof(string),
            typeof(SearchBoxView),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty StatusTextProperty =
        DependencyProperty.Register(
            nameof(StatusText),
            typeof(string),
            typeof(SearchBoxView),
            new PropertyMetadata("0 处"));

    public static readonly DependencyProperty SearchBoxWidthProperty =
        DependencyProperty.Register(
            nameof(SearchBoxWidth),
            typeof(double),
            typeof(SearchBoxView),
            new PropertyMetadata(212.0));

    public static readonly DependencyProperty SearchBackgroundProperty =
        DependencyProperty.Register(
            nameof(SearchBackground),
            typeof(Brush),
            typeof(SearchBoxView),
            new PropertyMetadata(null));

    public static readonly DependencyProperty SearchBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SearchBorderBrush),
            typeof(Brush),
            typeof(SearchBoxView),
            new PropertyMetadata(null));

    public static readonly DependencyProperty IsSearchEnabledProperty =
        DependencyProperty.Register(
            nameof(IsSearchEnabled),
            typeof(bool),
            typeof(SearchBoxView),
            new PropertyMetadata(true));

    public static readonly DependencyProperty QueryControlsVisibilityProperty =
        DependencyProperty.Register(
            nameof(QueryControlsVisibility),
            typeof(Visibility),
            typeof(SearchBoxView),
            new PropertyMetadata(Visibility.Collapsed));

    public static readonly DependencyProperty ClearButtonVisibilityProperty =
        DependencyProperty.Register(
            nameof(ClearButtonVisibility),
            typeof(Visibility),
            typeof(SearchBoxView),
            new PropertyMetadata(Visibility.Collapsed));

    public static readonly DependencyProperty MatchCaseProperty =
        DependencyProperty.Register(
            nameof(MatchCase),
            typeof(bool),
            typeof(SearchBoxView),
            new PropertyMetadata(false));

    public static readonly DependencyProperty MatchWholeWordProperty =
        DependencyProperty.Register(
            nameof(MatchWholeWord),
            typeof(bool),
            typeof(SearchBoxView),
            new PropertyMetadata(false));

    public static readonly DependencyProperty PreviousCommandProperty =
        RegisterCommand(nameof(PreviousCommand));

    public static readonly DependencyProperty NextCommandProperty =
        RegisterCommand(nameof(NextCommand));

    public static readonly DependencyProperty ClearCommandProperty =
        RegisterCommand(nameof(ClearCommand));

    public SearchBoxView()
    {
        InitializeComponent();
    }

    public event TextChangedEventHandler? QueryTextChanged;

    public event RoutedEventHandler? MatchOptionsChanged;

    public event RoutedEventHandler? QueryGotFocus;

    public event RoutedEventHandler? QueryLostFocus;

    public string QueryText
    {
        get => (string)GetValue(QueryTextProperty);
        set => SetValue(QueryTextProperty, value);
    }

    public string StatusText
    {
        get => (string)GetValue(StatusTextProperty);
        set => SetValue(StatusTextProperty, value);
    }

    public double SearchBoxWidth
    {
        get => (double)GetValue(SearchBoxWidthProperty);
        set => SetValue(SearchBoxWidthProperty, value);
    }

    public Brush? SearchBackground
    {
        get => (Brush?)GetValue(SearchBackgroundProperty);
        set => SetValue(SearchBackgroundProperty, value);
    }

    public Brush? SearchBorderBrush
    {
        get => (Brush?)GetValue(SearchBorderBrushProperty);
        set => SetValue(SearchBorderBrushProperty, value);
    }

    public bool IsSearchEnabled
    {
        get => (bool)GetValue(IsSearchEnabledProperty);
        set => SetValue(IsSearchEnabledProperty, value);
    }

    public Visibility QueryControlsVisibility
    {
        get => (Visibility)GetValue(QueryControlsVisibilityProperty);
        set => SetValue(QueryControlsVisibilityProperty, value);
    }

    public Visibility ClearButtonVisibility
    {
        get => (Visibility)GetValue(ClearButtonVisibilityProperty);
        set => SetValue(ClearButtonVisibilityProperty, value);
    }

    public bool MatchCase
    {
        get => (bool)GetValue(MatchCaseProperty);
        set => SetValue(MatchCaseProperty, value);
    }

    public bool MatchWholeWord
    {
        get => (bool)GetValue(MatchWholeWordProperty);
        set => SetValue(MatchWholeWordProperty, value);
    }

    public ICommand? PreviousCommand
    {
        get => (ICommand?)GetValue(PreviousCommandProperty);
        set => SetValue(PreviousCommandProperty, value);
    }

    public ICommand? NextCommand
    {
        get => (ICommand?)GetValue(NextCommandProperty);
        set => SetValue(NextCommandProperty, value);
    }

    public ICommand? ClearCommand
    {
        get => (ICommand?)GetValue(ClearCommandProperty);
        set => SetValue(ClearCommandProperty, value);
    }

    public void FocusQuery(FocusState focusState)
    {
        QueryBox.Focus(focusState);
    }

    public void SelectAllQueryText()
    {
        QueryBox.SelectAll();
    }

    private static DependencyProperty RegisterCommand(string propertyName)
    {
        return DependencyProperty.Register(
            propertyName,
            typeof(ICommand),
            typeof(SearchBoxView),
            new PropertyMetadata(null));
    }

    private void QueryBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        QueryTextChanged?.Invoke(this, e);
    }

    private void MatchOption_Click(object sender, RoutedEventArgs e)
    {
        MatchOptionsChanged?.Invoke(this, e);
    }

    private void QueryBox_GotFocus(object sender, RoutedEventArgs e)
    {
        QueryGotFocus?.Invoke(this, e);
    }

    private void QueryBox_LostFocus(object sender, RoutedEventArgs e)
    {
        QueryLostFocus?.Invoke(this, e);
    }
}
