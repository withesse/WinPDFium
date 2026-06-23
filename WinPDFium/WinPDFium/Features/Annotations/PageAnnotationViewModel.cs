using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace WinPDFium;

internal sealed class PageAnnotationViewModel : INotifyPropertyChanged
{
    private double _left;
    private double _top;
    private double _width;
    private double _height;
    private string _label;

    public PageAnnotationViewModel(
        double left,
        double top,
        double width,
        double height,
        string kind,
        string label,
        SolidColorBrush fill,
        SolidColorBrush stroke,
        PointCollection? points = null)
    {
        _left = left;
        _top = top;
        _width = width;
        _height = height;
        Kind = kind;
        _label = label;
        Fill = fill;
        Stroke = stroke;
        Points = points ?? new PointCollection();
        Windows.Foundation.Point? previous = null;
        foreach (Windows.Foundation.Point point in Points)
        {
            if (previous is Windows.Foundation.Point previousPoint)
            {
                InkSegments.Add(new InkSegmentViewModel(previousPoint, point));
            }

            InkPoints.Add(new InkPointViewModel(point.X - 2, point.Y - 2));
            previous = point;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public double Left
    {
        get => _left;
        set
        {
            if (SetField(ref _left, value))
            {
                OnPropertyChanged(nameof(Margin));
            }
        }
    }

    public double Top
    {
        get => _top;
        set
        {
            if (SetField(ref _top, value))
            {
                OnPropertyChanged(nameof(Margin));
            }
        }
    }

    public double Width
    {
        get => _width;
        set => SetField(ref _width, value);
    }

    public double Height
    {
        get => _height;
        set => SetField(ref _height, value);
    }

    public Thickness Margin => new(Left, Top, 0, 0);

    public string Kind { get; }

    public string Label
    {
        get => _label;
        set => SetField(ref _label, value);
    }

    public SolidColorBrush Fill { get; }

    public SolidColorBrush Stroke { get; }

    public PointCollection Points { get; private set; }

    public ObservableCollection<InkPointViewModel> InkPoints { get; } = new();

    public ObservableCollection<InkSegmentViewModel> InkSegments { get; } = new();

    public Visibility BoxVisibility => InkPoints.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    public Visibility InkVisibility => InkPoints.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public bool HasInk => InkPoints.Count > 0;

    public void AppendInkPoint(Windows.Foundation.Point point)
    {
        var next = new PointCollection();
        foreach (Windows.Foundation.Point existing in Points)
        {
            next.Add(existing);
        }

        Windows.Foundation.Point? previous = Points.Count == 0 ? null : Points[Points.Count - 1];
        next.Add(point);
        Points = next;
        if (previous is Windows.Foundation.Point previousPoint)
        {
            InkSegments.Add(new InkSegmentViewModel(previousPoint, point));
        }

        InkPoints.Add(new InkPointViewModel(point.X - 2, point.Y - 2));
        OnPropertyChanged(nameof(Points));
        OnPropertyChanged(nameof(BoxVisibility));
        OnPropertyChanged(nameof(InkVisibility));
        OnPropertyChanged(nameof(HasInk));
    }

    public void Scale(double xFactor, double yFactor)
    {
        if (xFactor <= 0 || yFactor <= 0)
        {
            return;
        }

        Left *= xFactor;
        Top *= yFactor;
        Width *= xFactor;
        Height *= yFactor;
        TransformInkPoints(point => new Windows.Foundation.Point(point.X * xFactor, point.Y * yFactor));
    }

    public void RotateClockwise(double oldPageWidth, double oldPageHeight, double newPageWidth, double newPageHeight)
    {
        if (oldPageWidth <= 0 || oldPageHeight <= 0 || newPageWidth <= 0 || newPageHeight <= 0)
        {
            return;
        }

        Windows.Foundation.Point Transform(Windows.Foundation.Point point)
        {
            return new Windows.Foundation.Point(
                Math.Clamp(oldPageHeight - point.Y, 0, newPageWidth),
                Math.Clamp(point.X, 0, newPageHeight));
        }

        if (HasInk)
        {
            Left = 0;
            Top = 0;
            Width = newPageWidth;
            Height = newPageHeight;
            TransformInkPoints(Transform);
            return;
        }

        Windows.Foundation.Point[] corners =
        [
            Transform(new Windows.Foundation.Point(Left, Top)),
            Transform(new Windows.Foundation.Point(Left + Width, Top)),
            Transform(new Windows.Foundation.Point(Left, Top + Height)),
            Transform(new Windows.Foundation.Point(Left + Width, Top + Height))
        ];

        double left = corners.Min(point => point.X);
        double top = corners.Min(point => point.Y);
        double right = corners.Max(point => point.X);
        double bottom = corners.Max(point => point.Y);

        Left = left;
        Top = top;
        Width = Math.Max(1, right - left);
        Height = Math.Max(1, bottom - top);
    }

    private void TransformInkPoints(Func<Windows.Foundation.Point, Windows.Foundation.Point> transform)
    {
        if (Points.Count == 0)
        {
            return;
        }

        var next = new PointCollection();
        foreach (Windows.Foundation.Point point in Points)
        {
            next.Add(transform(point));
        }

        Points = next;
        RebuildInkVisuals();
        OnPropertyChanged(nameof(Points));
    }

    private void RebuildInkVisuals()
    {
        InkPoints.Clear();
        InkSegments.Clear();

        Windows.Foundation.Point? previous = null;
        foreach (Windows.Foundation.Point point in Points)
        {
            if (previous is Windows.Foundation.Point previousPoint)
            {
                InkSegments.Add(new InkSegmentViewModel(previousPoint, point));
            }

            InkPoints.Add(new InkPointViewModel(point.X - 2, point.Y - 2));
            previous = point;
        }

        OnPropertyChanged(nameof(BoxVisibility));
        OnPropertyChanged(nameof(InkVisibility));
        OnPropertyChanged(nameof(HasInk));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
