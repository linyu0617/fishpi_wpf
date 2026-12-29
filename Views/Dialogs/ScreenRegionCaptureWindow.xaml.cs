using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using FishPi.Desktop.Helpers;

namespace FishPi.Desktop.Views.Dialogs;

public partial class ScreenRegionCaptureWindow : Window
{
    private const double MinSelectionEdge = 6;

    private BitmapSource? _screenSnapshot;
    private VirtualScreenBounds _screenBounds;
    private Point? _dragStart;
    private bool _isDragging;

    public BitmapSource? CapturedRegion { get; private set; }

    private ScreenRegionCaptureWindow(BitmapSource screenSnapshot, VirtualScreenBounds screenBounds)
    {
        _screenSnapshot = screenSnapshot;
        _screenBounds = screenBounds;

        InitializeComponent();
        Loaded += OnLoaded;
        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
    }

    public static BitmapSource? PickRegion()
    {
        var bounds = PrimaryScreenCapture.GetVirtualScreenBounds();
        var snapshot = PrimaryScreenCapture.CaptureVirtualScreen();
        var window = new ScreenRegionCaptureWindow(snapshot, bounds);
        return window.ShowDialog() == true ? window.CapturedRegion : null;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Left = _screenBounds.Left;
        Top = _screenBounds.Top;
        Width = _screenBounds.Width;
        Height = _screenBounds.Height;

        BackgroundImage.Source = _screenSnapshot;
        BackgroundImage.Width = _screenBounds.Width;
        BackgroundImage.Height = _screenBounds.Height;

        UpdateDimRectangles(Rect.Empty);
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_screenSnapshot is null)
        {
            return;
        }

        _dragStart = e.GetPosition(RootGrid);
        _isDragging = true;
        CaptureMouse();
        UpdateDimRectangles(Rect.Empty);
        SelectionChrome.Visibility = Visibility.Collapsed;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || _dragStart is not Point start)
        {
            return;
        }

        var current = e.GetPosition(RootGrid);
        var selection = CreateNormalizedRect(start, current);
        UpdateDimRectangles(selection);
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging || _dragStart is not Point start || _screenSnapshot is null)
        {
            return;
        }

        _isDragging = false;
        ReleaseMouseCapture();

        var selection = CreateNormalizedRect(start, e.GetPosition(RootGrid));
        if (selection.Width < MinSelectionEdge || selection.Height < MinSelectionEdge)
        {
            DialogResult = false;
            Close();
            return;
        }

        var rect = new Int32Rect(
            (int)Math.Round(selection.X),
            (int)Math.Round(selection.Y),
            (int)Math.Round(selection.Width),
            (int)Math.Round(selection.Height));

        CapturedRegion = PrimaryScreenCapture.Crop(_screenSnapshot, rect);
        DialogResult = true;
        Close();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }

    private static Rect CreateNormalizedRect(Point start, Point end)
    {
        var x = Math.Min(start.X, end.X);
        var y = Math.Min(start.Y, end.Y);
        var width = Math.Abs(end.X - start.X);
        var height = Math.Abs(end.Y - start.Y);
        return new Rect(x, y, width, height);
    }

    private void UpdateDimRectangles(Rect selection)
    {
        var totalWidth = RootGrid.ActualWidth > 0 ? RootGrid.ActualWidth : _screenBounds.Width;
        var totalHeight = RootGrid.ActualHeight > 0 ? RootGrid.ActualHeight : _screenBounds.Height;

        if (selection.IsEmpty || selection.Width <= 0 || selection.Height <= 0)
        {
            SetRectangle(DimTop, 0, 0, totalWidth, totalHeight);
            SetRectangle(DimLeft, 0, 0, 0, 0);
            SetRectangle(DimRight, 0, 0, 0, 0);
            SetRectangle(DimBottom, 0, 0, 0, 0);
            SelectionChrome.Visibility = Visibility.Collapsed;
            return;
        }

        SetRectangle(DimTop, 0, 0, totalWidth, selection.Top);
        SetRectangle(DimLeft, 0, selection.Top, selection.Left, selection.Height);
        SetRectangle(
            DimRight,
            selection.Right,
            selection.Top,
            Math.Max(0, totalWidth - selection.Right),
            selection.Height);
        SetRectangle(
            DimBottom,
            0,
            selection.Bottom,
            totalWidth,
            Math.Max(0, totalHeight - selection.Bottom));

        Canvas.SetLeft(SelectionChrome, selection.X);
        Canvas.SetTop(SelectionChrome, selection.Y);
        SelectionChrome.Width = selection.Width;
        SelectionChrome.Height = selection.Height;
        SelectionChrome.Visibility = Visibility.Visible;
    }

    private static void SetRectangle(Rectangle rectangle, double x, double y, double width, double height)
    {
        Canvas.SetLeft(rectangle, x);
        Canvas.SetTop(rectangle, y);
        rectangle.Width = Math.Max(0, width);
        rectangle.Height = Math.Max(0, height);
    }
}