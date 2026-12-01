using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ViewDesignerTool.Views;

/// <summary>A focused bitmap cleanup view for any visual part.</summary>
public partial class VisualPartCleanupWindow : Window
{
    private enum Tool
    {
        Eraser,
        ConcaveEraser,
        Repair,
        Eyedropper,
        Pencil,
        MagicWand,
        Rotate,
        RectangleSelect,
        EllipseSelect,
        PolygonSelect,
    }
    private enum BrushShape
    {
        Circle,
        Square,
        Concave,
    }

    private readonly WriteableBitmap _bitmap;
    private readonly byte[] _pixels;
    private readonly byte[] _originalPixels;
    private readonly int _stride;
    private readonly bool[] _selectedPixels;
    private readonly WriteableBitmap _selectionBitmap;
    private readonly Stack<byte[]> _undoHistory = new();
    private Tool _tool = Tool.Eraser;
    private BrushShape _brushShape = BrushShape.Circle;
    private BrushShape ActiveBrushShape => _tool == Tool.Pencil ? BrushShape.Circle : _brushShape;
    private double _squareRotation;
    private double _rectangleSelectionRotation;
    private double _concaveRotation;
    private bool _concaveFlipHorizontal;
    private bool _concaveFlipVertical;
    private Color _color = Colors.Black;
    private bool _drawing;
    private Point _lastPoint;
    private bool _selectingArea;
    private Point _selectionStart;
    private readonly List<Point> _polygonSelectionPoints = new();
    private bool _polygonSelectionComplete;
    private byte[]? _copiedPixels;
    private bool[]? _copiedMask;
    private int _copiedWidth;
    private int _copiedHeight;
    private int _copiedX;
    private int _copiedY;
    private byte[]? _floatingPixels;
    private bool[]? _floatingMask;
    private int _floatingWidth;
    private int _floatingHeight;
    private int _floatingX;
    private int _floatingY;
    private bool _movingPaste;
    private Point _pasteMoveStart;
    private int _pasteStartX;
    private int _pasteStartY;
    private bool _rotatingPart;
    private double _rotationStartPointerAngle;
    private double _rotationPreviewDegrees;
    private byte[]? _rotationStartPixels;

    public BitmapSource EditedBitmap => _bitmap;
    public bool HasChanges { get; private set; }
    public string SelectedBackground { get; private set; } = "Dark";

    public VisualPartCleanupWindow(
        string partName,
        BitmapSource source,
        BitmapSource? originalSource = null,
        string cleanupBackground = "Dark"
    )
    {
        InitializeComponent();
        SelectedBackground = NormalizeBackground(cleanupBackground);
        _backgroundChoice.SelectedItem = _backgroundChoice.Items
            .OfType<ComboBoxItem>()
            .First(item => string.Equals(item.Tag?.ToString(), SelectedBackground,
                StringComparison.OrdinalIgnoreCase));
        Title = $"Clean Up {partName}";
        _bitmap = new WriteableBitmap(source.Format == PixelFormats.Bgra32
            ? source
            : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0));
        _stride = _bitmap.PixelWidth * 4;
        _pixels = new byte[_stride * _bitmap.PixelHeight];
        _bitmap.CopyPixels(_pixels, _stride, 0);
        BitmapSource original = originalSource ?? source;
        BitmapSource originalBgra = original.Format == PixelFormats.Bgra32
            ? original
            : new FormatConvertedBitmap(original, PixelFormats.Bgra32, null, 0);
        _originalPixels = new byte[_pixels.Length];
        originalBgra.CopyPixels(_originalPixels, _stride, 0);
        _selectedPixels = new bool[_bitmap.PixelWidth * _bitmap.PixelHeight];
        _selectionBitmap = new WriteableBitmap(
            _bitmap.PixelWidth,
            _bitmap.PixelHeight,
            _bitmap.DpiX,
            _bitmap.DpiY,
            PixelFormats.Bgra32,
            null
        );
        _image.Source = _bitmap;
        _selectionOverlay.Source = _selectionBitmap;
        _image.Width = _bitmap.PixelWidth;
        _image.Height = _bitmap.PixelHeight;
        _canvas.Width = _bitmap.PixelWidth;
        _canvas.Height = _bitmap.PixelHeight;
        InitializeRotationMenuPreviews();
        SelectToolButton(null);
        SelectBrushShape(BrushShape.Circle);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Closing the cleanup window is the apply action for this editor. Do not
        // silently discard a paste that is still floating when the user clicks X.
        CommitFloatingPaste();
        base.OnClosing(e);
    }

    private void RevertToOriginalClick(object sender, RoutedEventArgs e)
    {
        PushUndo();
        Buffer.BlockCopy(_originalPixels, 0, _pixels, 0, _pixels.Length);
        _bitmap.WritePixels(
            new Int32Rect(0, 0, _bitmap.PixelWidth, _bitmap.PixelHeight),
            _pixels,
            _stride,
            0
        );
        CancelFloatingPaste();
        Array.Clear(_selectedPixels);
        RefreshSelectionOverlay();
        HasChanges = true;
    }

    private void PushUndo()
    {
        if (_undoHistory.Count > 0 && _undoHistory.Peek().AsSpan().SequenceEqual(_pixels))
            return;
        _undoHistory.Push((byte[])_pixels.Clone());
        while (_undoHistory.Count > 50)
        {
            byte[][] entries = _undoHistory.Reverse().Skip(1).ToArray();
            _undoHistory.Clear();
            foreach (byte[] entry in entries)
                _undoHistory.Push(entry);
        }
        _undoButton.IsEnabled = true;
    }

    private void UndoClick(object? sender, RoutedEventArgs e)
    {
        if (_floatingPixels != null)
        {
            CancelFloatingPaste();
            _selectionStatusText.Text = "Floating paste cancelled";
            return;
        }
        if (_undoHistory.Count == 0)
            return;
        byte[] previous = _undoHistory.Pop();
        Buffer.BlockCopy(previous, 0, _pixels, 0, _pixels.Length);
        _bitmap.WritePixels(new Int32Rect(0, 0, _bitmap.PixelWidth, _bitmap.PixelHeight),
            _pixels, _stride, 0);
        Array.Clear(_selectedPixels);
        RefreshSelectionOverlay();
        _undoButton.IsEnabled = _undoHistory.Count > 0;
        HasChanges = !_pixels.AsSpan().SequenceEqual(_originalPixels);
        _selectionStatusText.Text = "Undid last cleanup edit";
    }

    private void BackgroundChoiceChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_editorViewport == null || _backgroundChoice.SelectedItem is not ComboBoxItem item)
            return;
        SelectedBackground = NormalizeBackground(item.Tag?.ToString());
        _editorViewport.Background = SelectedBackground switch
        {
            "Light" => Brushes.White,
            "Gray" => new SolidColorBrush(Color.FromRgb(128, 128, 128)),
            "Checkerboard" => (Brush)FindResource("CleanupCheckerboard"),
            _ => new SolidColorBrush(Color.FromRgb(36, 40, 45)),
        };
    }

    private static string NormalizeBackground(string? background) => background switch
    {
        "Light" => "Light",
        "Gray" => "Gray",
        "Checkerboard" => "Checkerboard",
        _ => "Dark",
    };

    private void ClearOutsideClick(object sender, RoutedEventArgs e)
    {
        CommitFloatingPaste();
        PushUndo();
        int width = _bitmap.PixelWidth;
        int height = _bitmap.PixelHeight;
        if (width == 0 || height == 0)
            return;

        // Find the dominant opaque color around the bitmap perimeter. This identifies
        // a photographic background without treating enclosed areas of the same color
        // (for example a white shirt) as outside the part.
        var buckets = new Dictionary<int, (int Count, long B, long G, long R, long A)>();
        for (int x = 0; x < width; x++)
        {
            AddBorderPixel(x, 0);
            if (height > 1) AddBorderPixel(x, height - 1);
        }
        for (int y = 1; y < height - 1; y++)
        {
            AddBorderPixel(0, y);
            if (width > 1) AddBorderPixel(width - 1, y);
        }

        if (buckets.Count == 0)
            return;
        var background = buckets.Values.MaxBy(value => value.Count);
        byte targetB = (byte)(background.B / background.Count);
        byte targetG = (byte)(background.G / background.Count);
        byte targetR = (byte)(background.R / background.Count);
        byte targetA = (byte)(background.A / background.Count);
        int tolerance = (int)Math.Round(_wandTolerance.Value * 2.55);
        var outside = new bool[width * height];
        var queued = new bool[outside.Length];
        var queue = new Queue<int>();

        for (int x = 0; x < width; x++)
        {
            EnqueueIfBackground(x, 0);
            if (height > 1) EnqueueIfBackground(x, height - 1);
        }
        for (int y = 1; y < height - 1; y++)
        {
            EnqueueIfBackground(0, y);
            if (width > 1) EnqueueIfBackground(width - 1, y);
        }

        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            if (!MatchesBackground(index))
                continue;
            outside[index] = true;
            int x = index % width;
            int y = index / width;
            Enqueue(x - 1, y);
            Enqueue(x + 1, y);
            Enqueue(x, y - 1);
            Enqueue(x, y + 1);
        }

        bool changed = false;
        for (int index = 0; index < outside.Length; index++)
        {
            if (!outside[index])
                continue;
            int offset = index * 4;
            if (_pixels[offset + 3] != 0)
                changed = true;
            _pixels[offset] = 0;
            _pixels[offset + 1] = 0;
            _pixels[offset + 2] = 0;
            _pixels[offset + 3] = 0;
        }
        if (!changed)
            return;
        _bitmap.WritePixels(new Int32Rect(0, 0, width, height), _pixels, _stride, 0);
        Array.Clear(_selectedPixels);
        RefreshSelectionOverlay();
        HasChanges = true;

        void AddBorderPixel(int x, int y)
        {
            int offset = y * _stride + x * 4;
            byte alpha = _pixels[offset + 3];
            if (alpha < 16)
                return;
            int key = (_pixels[offset] >> 3)
                | ((_pixels[offset + 1] >> 3) << 5)
                | ((_pixels[offset + 2] >> 3) << 10);
            buckets.TryGetValue(key, out var value);
            buckets[key] = (value.Count + 1, value.B + _pixels[offset],
                value.G + _pixels[offset + 1], value.R + _pixels[offset + 2],
                value.A + alpha);
        }

        bool MatchesBackground(int index)
        {
            int offset = index * 4;
            if (_pixels[offset + 3] < 16)
                return true;
            return Math.Abs(_pixels[offset] - targetB) <= tolerance
                && Math.Abs(_pixels[offset + 1] - targetG) <= tolerance
                && Math.Abs(_pixels[offset + 2] - targetR) <= tolerance
                && Math.Abs(_pixels[offset + 3] - targetA) <= tolerance;
        }

        void EnqueueIfBackground(int x, int y)
        {
            int index = y * width + x;
            if (!MatchesBackground(index))
                return;
            Enqueue(x, y);
        }

        void Enqueue(int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
                return;
            int index = y * width + x;
            if (queued[index])
                return;
            queued[index] = true;
            queue.Enqueue(index);
        }
    }

    private void ToolClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } button && Enum.TryParse(tag, out Tool tool))
        {
            _tool = tool;
            SelectToolButton(button);
            if (tool == Tool.PolygonSelect)
                BeginPolygonSelection();
            if (tool == Tool.Eraser)
            {
                SelectBrushShape(BrushShape.Circle);
            }
            else if (tool == Tool.Pencil)
            {
                ClearEraserTipHighlights();
            }
        }
    }

    private void SetPencilColorClick(object sender, RoutedEventArgs e)
    {
        try
        {
            object? converted=ColorConverter.ConvertFromString(_pencilColorText.Text.Trim());
            if(converted is not Color selected)
                throw new FormatException("Enter a valid color.");
            _color=selected.A==0?Color.FromArgb(255,selected.R,selected.G,selected.B):selected;
            _pencilColorSwatch.Background=new SolidColorBrush(_color);
            _pencilColorText.Text=$"#{_color.R:X2}{_color.G:X2}{_color.B:X2}";
            _tool=Tool.Pencil;
            SelectToolButton(_pencilButton);
            ClearEraserTipHighlights();
            _selectionStatusText.Text=$"Pencil color: {_pencilColorText.Text}";
        }
        catch(Exception)
        {
            _selectionStatusText.Text="Invalid color. Use #RRGGBB, #AARRGGBB, or a color name.";
            _pencilColorText.Focus();
            _pencilColorText.SelectAll();
        }
    }

    private void SelectToolButton(Button? selected)
    {
        foreach (Button button in new[]
                 {
                     _repairButton,
                     _eyedropperButton,
                     _pencilButton,
                     _magicWandButton,
                     _rotatePartButton,
                     _rectangleSelectButton,
                     _ellipseSelectButton,
                     _polygonSelectButton,
                 })
            button.Background = ReferenceEquals(button, selected) ? Brushes.LightSkyBlue : null;
        _canvas.Cursor = _tool is Tool.MagicWand or Tool.Eyedropper
            ? Cursors.Cross
            : _tool == Tool.Rotate ? Cursors.Hand
            : _tool is Tool.RectangleSelect or Tool.EllipseSelect or Tool.PolygonSelect
                ? Cursors.Cross : Cursors.None;
    }

    private void CanvasDown(object sender, MouseButtonEventArgs e)
    {
        Point point = e.GetPosition(_canvas);
        if (_tool == Tool.Rotate)
        {
            CommitFloatingPaste();
            _rotationStartPixels = (byte[])_pixels.Clone();
            _rotationStartPointerAngle = RotationPointerAngle(point);
            _rotationPreviewDegrees = 0;
            _rotatingPart = true;
            _image.RenderTransformOrigin = new Point(.5, .5);
            _image.RenderTransform = new RotateTransform(0);
            _canvas.CaptureMouse();
            e.Handled = true;
            return;
        }
        if (_tool == Tool.PolygonSelect)
        {
            CancelFloatingPaste();
            if (_polygonSelectionComplete)
                BeginPolygonSelection();
            AddPolygonSelectionPoint(point);
            if (e.ClickCount >= 2)
                CompletePolygonSelection();
            e.Handled = true;
            return;
        }
        if (_floatingPixels != null && IsInsideFloatingPaste(point))
        {
            _movingPaste = true;
            _pasteMoveStart = point;
            _pasteStartX = _floatingX;
            _pasteStartY = _floatingY;
            _canvas.CaptureMouse();
            e.Handled = true;
            return;
        }
        if (_tool is Tool.RectangleSelect or Tool.EllipseSelect)
        {
            CancelFloatingPaste();
            _selectingArea = true;
            _selectionStart = point;
            UpdateAreaSelection(point);
            _canvas.CaptureMouse();
            e.Handled = true;
            return;
        }
        if (_tool == Tool.MagicWand)
        {
            SelectConnectedColor(point);
            e.Handled = true;
            return;
        }
        if (_tool == Tool.Eyedropper)
        {
            int x = Math.Clamp((int)point.X, 0, _bitmap.PixelWidth - 1);
            int y = Math.Clamp((int)point.Y, 0, _bitmap.PixelHeight - 1);
            int offset = FindNearestVisiblePixelOffset(x, y);
            if (offset < 0)
            {
                _selectionStatusText.Text = "No visible color at that point";
                e.Handled = true;
                return;
            }
            // Pencil is a restoration tool here. Sampling an anti-aliased edge
            // must not carry a zero/partial alpha into an invisible paint color.
            _color = Color.FromArgb(255, _pixels[offset + 2], _pixels[offset + 1], _pixels[offset]);
            _tool = Tool.Pencil;
            SelectToolButton(_pencilButton);
            ClearEraserTipHighlights();
            _selectionStatusText.Text = $"Color sampled: #{_color.R:X2}{_color.G:X2}{_color.B:X2}";
            e.Handled = true;
            return;
        }
        if (ActiveBrushShape == BrushShape.Concave)
        {
            PushUndo();
            _drawing = false;
            ApplyLine(point, point);
            e.Handled = true;
            return;
        }
        PushUndo();
        _drawing = true;
        _lastPoint = point;
        ApplyLine(point, point);
        _canvas.CaptureMouse();
    }

    private int FindNearestVisiblePixelOffset(int centerX, int centerY)
    {
        int direct = centerY * _stride + centerX * 4;
        if (_pixels[direct + 3] >= 16)
            return direct;
        const int searchRadius = 8;
        int bestOffset = -1;
        int bestDistance = int.MaxValue;
        for (int y = Math.Max(0, centerY - searchRadius);
             y <= Math.Min(_bitmap.PixelHeight - 1, centerY + searchRadius); y++)
        for (int x = Math.Max(0, centerX - searchRadius);
             x <= Math.Min(_bitmap.PixelWidth - 1, centerX + searchRadius); x++)
        {
            int offset = y * _stride + x * 4;
            if (_pixels[offset + 3] < 16)
                continue;
            int dx = x - centerX, dy = y - centerY;
            int distance = dx * dx + dy * dy;
            if (distance >= bestDistance)
                continue;
            bestDistance = distance;
            bestOffset = offset;
        }
        return bestOffset;
    }

    private void CanvasMove(object sender, MouseEventArgs e)
    {
        Point point = e.GetPosition(_canvas);
        PositionBrushCursor(point);
        if (_tool == Tool.PolygonSelect && !_polygonSelectionComplete
            && _polygonSelectionPoints.Count > 0)
            UpdatePolygonSelectionOutline(point, includePreviewPoint: true);
        if (_rotatingPart && e.LeftButton == MouseButtonState.Pressed)
        {
            _rotationPreviewDegrees = NormalizeDegrees(
                RotationPointerAngle(point) - _rotationStartPointerAngle
            );
            _image.RenderTransform = new RotateTransform(_rotationPreviewDegrees);
            e.Handled = true;
            return;
        }
        if (_movingPaste && e.LeftButton == MouseButtonState.Pressed)
        {
            Vector delta = point - _pasteMoveStart;
            _floatingX = _pasteStartX + (int)Math.Round(delta.X);
            _floatingY = _pasteStartY + (int)Math.Round(delta.Y);
            PositionFloatingPaste();
            e.Handled = true;
            return;
        }
        if (_selectingArea && e.LeftButton == MouseButtonState.Pressed)
        {
            UpdateAreaSelection(point);
            e.Handled = true;
            return;
        }
        if (!_drawing || e.LeftButton != MouseButtonState.Pressed)
            return;
        ApplyLine(_lastPoint, point);
        _lastPoint = point;
    }

    private void CanvasUp(object sender, MouseButtonEventArgs e)
    {
        if (_rotatingPart)
        {
            _rotatingPart = false;
            _canvas.ReleaseMouseCapture();
            _image.RenderTransform = Transform.Identity;
            if (Math.Abs(_rotationPreviewDegrees) >= .01)
                PushUndo();
            ApplyWholePartRotation(_rotationPreviewDegrees);
            e.Handled = true;
            return;
        }
        if (_movingPaste || _selectingArea)
        {
            _movingPaste = false;
            _selectingArea = false;
            _canvas.ReleaseMouseCapture();
            e.Handled = true;
            return;
        }
        _drawing = false;
        _canvas.ReleaseMouseCapture();
    }

    private void CanvasLeave(object sender, MouseEventArgs e)
    {
        if (!_drawing)
            PositionBrushCursor(e.GetPosition(_canvas));
    }

    private void EditorViewportMouseMove(object sender, MouseEventArgs e)
    {
        Point point = e.GetPosition(_canvas);
        PositionBrushCursor(point);
        if (_movingPaste && ReferenceEquals(Mouse.Captured, _editorViewport)
            && e.LeftButton == MouseButtonState.Pressed)
        {
            Vector delta = point - _pasteMoveStart;
            _floatingX = _pasteStartX + (int)Math.Round(delta.X);
            _floatingY = _pasteStartY + (int)Math.Round(delta.Y);
            PositionFloatingPaste();
            _selectionStatusText.Text = $"Paste position: {_floatingX}, {_floatingY}";
            e.Handled = true;
            return;
        }
        if (!_drawing || !ReferenceEquals(Mouse.Captured, _editorViewport)
            || e.LeftButton != MouseButtonState.Pressed)
            return;
        ApplyLine(_lastPoint, point);
        _lastPoint = point;
        e.Handled = true;
    }

    private void EditorViewportMouseDown(object sender, MouseButtonEventArgs e)
    {
        Point point = e.GetPosition(_canvas);

        if (_floatingPixels != null && IsInsideFloatingPaste(point))
        {
            _movingPaste = true;
            _pasteMoveStart = point;
            _pasteStartX = _floatingX;
            _pasteStartY = _floatingY;
            _editorViewport.CaptureMouse();
            _selectionStatusText.Text = "Dragging paste";
            e.Handled = true;
            return;
        }

        // The concave tip may straddle the bitmap while its center is over either
        // the image or the surrounding viewport. Handle it at preview level so
        // transparent pixels and the canvas boundary cannot swallow the click.
        if (_tool == Tool.ConcaveEraser && _brushShape == BrushShape.Concave)
        {
            PushUndo();
            ApplyLine(point, point);
            e.Handled = true;
            return;
        }

        bool insideBitmap = point.X >= 0 && point.X < _bitmap.PixelWidth
            && point.Y >= 0 && point.Y < _bitmap.PixelHeight;
        if (insideBitmap || _tool is Tool.Rotate or Tool.MagicWand or Tool.Eyedropper
            or Tool.RectangleSelect or Tool.EllipseSelect or Tool.PolygonSelect)
            return;

        PushUndo();
        _drawing = true;
        _lastPoint = point;
        ApplyLine(point, point);
        _editorViewport.CaptureMouse();
        e.Handled = true;
    }

    private void EditorViewportMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!ReferenceEquals(Mouse.Captured, _editorViewport))
            return;
        if (_movingPaste)
        {
            _movingPaste = false;
            _editorViewport.ReleaseMouseCapture();
            _selectionStatusText.Text = "Paste positioned: rotate if needed, then press Enter";
            e.Handled = true;
            return;
        }
        _drawing = false;
        _editorViewport.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void FlipHorizontalClick(object sender, RoutedEventArgs e) => FlipWholePart(true);
    private void FlipVerticalClick(object sender, RoutedEventArgs e) => FlipWholePart(false);

    private void FlipWholePart(bool horizontal)
    {
        CommitFloatingPaste();
        PushUndo();
        int width = _bitmap.PixelWidth;
        int height = _bitmap.PixelHeight;
        byte[] source = (byte[])_pixels.Clone();
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int sourceX = horizontal ? width - 1 - x : x;
            int sourceY = horizontal ? y : height - 1 - y;
            Buffer.BlockCopy(source, sourceY * _stride + sourceX * 4,
                _pixels, y * _stride + x * 4, 4);
        }
        CommitWholePartTransform();
    }

    private double RotationPointerAngle(Point point)
    {
        double centerX = _bitmap.PixelWidth / 2d;
        double centerY = _bitmap.PixelHeight / 2d;
        return Math.Atan2(point.Y - centerY, point.X - centerX) * 180 / Math.PI;
    }

    private static double NormalizeDegrees(double angle)
    {
        angle %= 360;
        if (angle > 180) angle -= 360;
        if (angle < -180) angle += 360;
        return angle;
    }

    private void ApplyWholePartRotation(double angleDegrees)
    {
        if (_rotationStartPixels == null || Math.Abs(angleDegrees) < .01)
            return;
        int width = _bitmap.PixelWidth;
        int height = _bitmap.PixelHeight;
        double centerX = (width - 1) / 2d;
        double centerY = (height - 1) / 2d;
        double radians = -angleDegrees * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        Array.Clear(_pixels);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            double dx = x - centerX;
            double dy = y - centerY;
            int sourceX = (int)Math.Round(centerX + dx * cosine - dy * sine);
            int sourceY = (int)Math.Round(centerY + dx * sine + dy * cosine);
            if (sourceX < 0 || sourceY < 0 || sourceX >= width || sourceY >= height)
                continue;
            Buffer.BlockCopy(_rotationStartPixels, sourceY * _stride + sourceX * 4,
                _pixels, y * _stride + x * 4, 4);
        }
        CommitWholePartTransform();
        _rotationStartPixels = null;
    }

    private void CommitWholePartTransform()
    {
        _bitmap.WritePixels(
            new Int32Rect(0, 0, _bitmap.PixelWidth, _bitmap.PixelHeight),
            _pixels, _stride, 0
        );
        Array.Clear(_selectedPixels);
        RefreshSelectionOverlay();
        HasChanges = true;
    }

    private enum RotationPreviewShape
    {
        SquareBrush,
        Concave,
        RectangleSelection,
    }

    private void InitializeRotationMenuPreviews()
    {
        PopulateRotationMenuPreviews(_squareRotationContextMenu, RotationPreviewShape.SquareBrush);
        PopulateRotationMenuPreviews(_concaveRotationContextMenu, RotationPreviewShape.Concave);
        PopulateRotationMenuPreviews(
            _rectangleSelectionRotationContextMenu,
            RotationPreviewShape.RectangleSelection
        );
    }

    private void PopulateRotationMenuPreviews(ContextMenu menu, RotationPreviewShape shape)
    {
        foreach (MenuItem item in menu.Items.OfType<MenuItem>())
        {
            if (item.Tag is not string tag || !double.TryParse(tag, out double angle))
                continue;
            item.Icon = CreateRotationPreview(shape, angle);
        }
    }

    private FrameworkElement CreateRotationPreview(RotationPreviewShape shape, double angle)
    {
        FrameworkElement cursor;
        switch (shape)
        {
            case RotationPreviewShape.Concave:
                cursor = new Viewbox
                {
                    Width = 25,
                    Height = 16,
                    Stretch = Stretch.Fill,
                    Child = new Path
                    {
                        Data = Geometry.Parse("M 0,0 L 100,0 L 100,0 A 50,50 0 0 0 100,100 L 0,100 Z"),
                        Fill = new SolidColorBrush(Color.FromArgb(90, 0, 174, 239)),
                        Stroke = Brushes.White,
                        StrokeThickness = 5,
                    },
                };
                cursor.RenderTransform = new TransformGroup
                {
                    Children =
                    {
                        new ScaleTransform(_concaveFlipHorizontal ? -1 : 1, _concaveFlipVertical ? -1 : 1),
                        new RotateTransform(angle),
                    },
                };
                break;
            case RotationPreviewShape.RectangleSelection:
                cursor = new Rectangle
                {
                    Width = 23,
                    Height = 14,
                    Fill = new SolidColorBrush(Color.FromArgb(45, 0, 174, 239)),
                    Stroke = Brushes.DeepSkyBlue,
                    StrokeThickness = 2,
                    StrokeDashArray = new DoubleCollection { 3, 2 },
                    RenderTransform = new RotateTransform(angle),
                };
                break;
            default:
                cursor = new Rectangle
                {
                    Width = 17,
                    Height = 17,
                    Fill = new SolidColorBrush(Color.FromArgb(75, 0, 174, 239)),
                    Stroke = Brushes.White,
                    StrokeThickness = 1.5,
                    RenderTransform = new RotateTransform(angle),
                };
                break;
        }
        cursor.RenderTransformOrigin = new Point(.5, .5);
        return new Border
        {
            Width = 36,
            Height = 32,
            Background = new SolidColorBrush(Color.FromRgb(35, 40, 46)),
            CornerRadius = new CornerRadius(3),
            Child = cursor,
        };
    }

    private void CircleTipClick(object sender, RoutedEventArgs e)
    {
        ActivateRegularEraser(BrushShape.Circle);
    }

    private void SquareTipClick(object sender, RoutedEventArgs e)
    {
        ActivateRegularEraser(BrushShape.Square);
    }

    private void SquareTipRightClick(object sender, MouseButtonEventArgs e)
    {
        ActivateRegularEraser(BrushShape.Square);
        if (_squareTipButton.ContextMenu is { } menu)
        {
            menu.PlacementTarget = _squareTipButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }
        e.Handled = true;
    }

    private void SquareRotationClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag }
            || !double.TryParse(tag, out double rotation))
            return;
        _squareRotation = rotation;
        _rotationText.Text = $"{rotation:0}°";
        _squareBrushCursor.RenderTransform = new RotateTransform(rotation);
        ActivateRegularEraser(BrushShape.Square);
    }

    private void ActivateRegularEraser(BrushShape shape)
    {
        _tool = Tool.Eraser;
        SelectToolButton(null);
        SelectBrushShape(shape);
    }

    private void RectangleSelectRightClick(object sender, MouseButtonEventArgs e)
    {
        _tool = Tool.RectangleSelect;
        SelectToolButton(_rectangleSelectButton);
        if (_rectangleSelectButton.ContextMenu is { } menu)
        {
            menu.PlacementTarget = _rectangleSelectButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }
        e.Handled = true;
    }

    private void RectangleSelectionRotationClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag }
            || !double.TryParse(tag, out double rotation))
            return;
        _rectangleSelectionRotation = rotation;
        _selectionRotationText.Text = $"{rotation:0}°";
        _tool = Tool.RectangleSelect;
        SelectToolButton(_rectangleSelectButton);
    }

    private void SelectBrushShape(BrushShape shape)
    {
        _brushShape = shape;
        _circleTipButton.Background = shape == BrushShape.Circle ? Brushes.LightSkyBlue : null;
        _squareTipButton.Background = shape == BrushShape.Square ? Brushes.LightSkyBlue : null;
        _concaveTipButton.Background = shape == BrushShape.Concave ? Brushes.LightSkyBlue : null;
        _brushCursor.Visibility = Visibility.Collapsed;
        _squareBrushCursor.Visibility = Visibility.Collapsed;
        _concaveBrushCursor.Visibility = Visibility.Collapsed;
    }

    private void ClearEraserTipHighlights()
    {
        _circleTipButton.Background = null;
        _squareTipButton.Background = null;
        _concaveTipButton.Background = null;
        _brushCursor.Visibility = Visibility.Collapsed;
        _squareBrushCursor.Visibility = Visibility.Collapsed;
        _concaveBrushCursor.Visibility = Visibility.Collapsed;
    }

    private void ConcaveTipClick(object sender, RoutedEventArgs e)
    {
        ActivateConcaveEraser();
    }

    private void ConcaveTipRightClick(object sender, MouseButtonEventArgs e)
    {
        ActivateConcaveEraser();
        if (_concaveTipButton.ContextMenu is { } menu)
        {
            menu.PlacementTarget = _concaveTipButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }
        e.Handled = true;
    }

    private void ConcaveRotationClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string tag })
        {
            return;
        }
        if (!double.TryParse(tag, out double rotation))
        {
            return;
        }
        _concaveRotation = rotation;
        _concaveRotationText.Text = $"{rotation:0}°";
        UpdateConcaveCursorTransform();
        ActivateConcaveEraser();
    }

    private void ConcaveFlipHorizontalClick(object sender, RoutedEventArgs e)
    {
        _concaveFlipHorizontal = !_concaveFlipHorizontal;
        _concaveFlipHorizontalButton.Background = _concaveFlipHorizontal
            ? Brushes.LightSkyBlue
            : null;
        UpdateConcaveCursorTransform();
        PopulateRotationMenuPreviews(_concaveRotationContextMenu, RotationPreviewShape.Concave);
        ActivateConcaveEraser();
    }

    private void ConcaveFlipVerticalClick(object sender, RoutedEventArgs e)
    {
        _concaveFlipVertical = !_concaveFlipVertical;
        _concaveFlipVerticalButton.Background = _concaveFlipVertical
            ? Brushes.LightSkyBlue
            : null;
        UpdateConcaveCursorTransform();
        PopulateRotationMenuPreviews(_concaveRotationContextMenu, RotationPreviewShape.Concave);
        ActivateConcaveEraser();
    }

    private void UpdateConcaveCursorTransform()
    {
        var transforms = new TransformGroup();
        transforms.Children.Add(new ScaleTransform(
            _concaveFlipHorizontal ? -1 : 1,
            _concaveFlipVertical ? -1 : 1));
        transforms.Children.Add(new RotateTransform(_concaveRotation));
        _concaveBrushCursor.RenderTransform = transforms;
    }

    private void ActivateConcaveEraser()
    {
        _tool = Tool.ConcaveEraser;
        SelectToolButton(null);
        SelectBrushShape(BrushShape.Concave);
    }

    private void ConcaveSizeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_concaveBrushCursor == null)
        {
            return;
        }
        double width = Math.Round(_concaveWidth.Value);
        double height = Math.Round(_concaveHeight.Value);
        _concaveBrushCursor.Width = width;
        _concaveBrushCursor.Height = height;
        _concaveWidthText.Text = $"{width:0} px";
        _concaveHeightText.Text = $"{height:0} px";
    }

    private void BrushSizeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_sizeText == null || _brushCursor == null)
            return;
        double size = Math.Round(e.NewValue);
        _sizeText.Text = $"{size:0} px";
        _brushCursor.Width = size;
        _brushCursor.Height = size;
        _squareBrushCursor.Width = size;
        _squareBrushCursor.Height = size;
    }

    private void ZoomChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_zoomTransform == null || _zoomText == null)
            return;
        _zoomTransform.ScaleX = e.NewValue;
        _zoomTransform.ScaleY = e.NewValue;
        _zoomText.Text = $"{e.NewValue * 100:0}%";
    }

    private void WindowPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            return;
        ChangeZoom(e.Delta > 0 ? .1 : -.1);
        e.Handled = true;
    }

    private void ChangeZoom(double amount) =>
        _zoom.Value = Math.Clamp(_zoom.Value + amount, _zoom.Minimum, _zoom.Maximum);

    private void PositionBrushCursor(Point point)
    {
        if (_tool is Tool.Eyedropper or Tool.MagicWand or Tool.RectangleSelect
            or Tool.EllipseSelect or Tool.PolygonSelect)
        {
            _brushCursor.Visibility = Visibility.Collapsed;
            _squareBrushCursor.Visibility = Visibility.Collapsed;
            _concaveBrushCursor.Visibility = Visibility.Collapsed;
            return;
        }
        _brushCursor.Visibility = Visibility.Collapsed;
        _squareBrushCursor.Visibility = Visibility.Collapsed;
        _concaveBrushCursor.Visibility = Visibility.Collapsed;
        BrushShape shape = ActiveBrushShape;
        if (shape == BrushShape.Concave)
        {
            Canvas.SetLeft(_concaveBrushCursor, point.X - _concaveWidth.Value / 2);
            Canvas.SetTop(_concaveBrushCursor, point.Y - _concaveHeight.Value / 2);
            _concaveBrushCursor.Visibility = Visibility.Visible;
            return;
        }
        double size = _size.Value;
        Shape cursor = shape == BrushShape.Circle ? _brushCursor : _squareBrushCursor;
        Canvas.SetLeft(cursor, point.X - size / 2);
        Canvas.SetTop(cursor, point.Y - size / 2);
        cursor.Visibility = Visibility.Visible;
    }

    private void SelectConnectedColor(Point point)
    {
        int width = _bitmap.PixelWidth;
        int height = _bitmap.PixelHeight;
        int startX = Math.Clamp((int)point.X, 0, width - 1);
        int startY = Math.Clamp((int)point.Y, 0, height - 1);
        int startOffset = startY * _stride + startX * 4;
        byte targetB = _pixels[startOffset];
        byte targetG = _pixels[startOffset + 1];
        byte targetR = _pixels[startOffset + 2];
        byte targetA = _pixels[startOffset + 3];
        int tolerance = (int)Math.Round(_wandTolerance.Value * 2.55);
        Array.Clear(_selectedPixels);
        var visited = new bool[_selectedPixels.Length];
        var queue = new Queue<int>();
        int start = startY * width + startX;
        visited[start] = true;
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int x = index % width;
            int y = index / width;
            int offset = y * _stride + x * 4;
            if (Math.Abs(_pixels[offset] - targetB) > tolerance
                || Math.Abs(_pixels[offset + 1] - targetG) > tolerance
                || Math.Abs(_pixels[offset + 2] - targetR) > tolerance
                || Math.Abs(_pixels[offset + 3] - targetA) > tolerance)
                continue;
            _selectedPixels[index] = true;
            Enqueue(x - 1, y);
            Enqueue(x + 1, y);
            Enqueue(x, y - 1);
            Enqueue(x, y + 1);
        }
        RefreshSelectionOverlay();

        void Enqueue(int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
                return;
            int index = y * width + x;
            if (visited[index])
                return;
            visited[index] = true;
            queue.Enqueue(index);
        }
    }

    private void RefreshSelectionOverlay()
    {
        byte[] overlay = new byte[_pixels.Length];
        for (int index = 0; index < _selectedPixels.Length; index++)
        {
            if (!_selectedPixels[index])
                continue;
            int offset = index * 4;
            overlay[offset] = 255;
            overlay[offset + 1] = 160;
            overlay[offset + 2] = 0;
            overlay[offset + 3] = 105;
        }
        _selectionBitmap.WritePixels(
            new Int32Rect(0, 0, _bitmap.PixelWidth, _bitmap.PixelHeight),
            overlay,
            _stride,
            0
        );
    }

    private void WindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && e.Key == Key.C)
        {
            CopySelection();
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && e.Key == Key.Z)
        {
            UndoClick(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && e.Key == Key.V)
        {
            PasteSelection();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Enter && _tool == Tool.PolygonSelect
            && _polygonSelectionPoints.Count >= 3)
        {
            CompletePolygonSelection();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Enter && _floatingPixels != null)
        {
            CommitFloatingPaste();
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)
            && e.Key is Key.Add or Key.OemPlus)
        {
            ChangeZoom(.1);
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)
            && e.Key is Key.Subtract or Key.OemMinus)
        {
            ChangeZoom(-.1);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape)
        {
            if (_floatingPixels != null)
            {
                CancelFloatingPaste();
                e.Handled = true;
                return;
            }
            _polygonSelectionPoints.Clear();
            _polygonSelectionComplete = false;
            _polygonSelectionOutline.Points.Clear();
            _polygonSelectionOutline.Visibility = Visibility.Collapsed;
            Array.Clear(_selectedPixels);
            RefreshSelectionOverlay();
            e.Handled = true;
            return;
        }
        if (e.Key != Key.Delete || !_selectedPixels.Any(selected => selected))
            return;
        PushUndo();
        for (int index = 0; index < _selectedPixels.Length; index++)
        {
            if (!_selectedPixels[index])
                continue;
            int offset = index * 4;
            _pixels[offset] = _pixels[offset + 1] = _pixels[offset + 2] = _pixels[offset + 3] = 0;
        }
        _bitmap.WritePixels(
            new Int32Rect(0, 0, _bitmap.PixelWidth, _bitmap.PixelHeight),
            _pixels,
            _stride,
            0
        );
        Array.Clear(_selectedPixels);
        RefreshSelectionOverlay();
        HasChanges = true;
        e.Handled = true;
    }

    private void UpdateAreaSelection(Point current)
    {
        int width = _bitmap.PixelWidth;
        int height = _bitmap.PixelHeight;
        int left = Math.Clamp((int)Math.Floor(Math.Min(_selectionStart.X, current.X)), 0, width - 1);
        int top = Math.Clamp((int)Math.Floor(Math.Min(_selectionStart.Y, current.Y)), 0, height - 1);
        int right = Math.Clamp((int)Math.Ceiling(Math.Max(_selectionStart.X, current.X)), left + 1, width);
        int bottom = Math.Clamp((int)Math.Ceiling(Math.Max(_selectionStart.Y, current.Y)), top + 1, height);
        Array.Clear(_selectedPixels);
        double centerX = (left + right) / 2d;
        double centerY = (top + bottom) / 2d;
        double radiusX = Math.Max(.5, (right - left) / 2d);
        double radiusY = Math.Max(.5, (bottom - top) / 2d);
        double radians = (_tool == Tool.RectangleSelect ? -_rectangleSelectionRotation : 0)
            * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        double boundX = Math.Abs(cosine) * radiusX + Math.Abs(sine) * radiusY;
        double boundY = Math.Abs(sine) * radiusX + Math.Abs(cosine) * radiusY;
        int selectionLeft = Math.Max(0, (int)Math.Floor(centerX - boundX));
        int selectionRight = Math.Min(width, (int)Math.Ceiling(centerX + boundX));
        int selectionTop = Math.Max(0, (int)Math.Floor(centerY - boundY));
        int selectionBottom = Math.Min(height, (int)Math.Ceiling(centerY + boundY));
        for (int y = selectionTop; y < selectionBottom; y++)
        for (int x = selectionLeft; x < selectionRight; x++)
        {
            double dx = x + .5 - centerX;
            double dy = y + .5 - centerY;
            double localX = dx * cosine - dy * sine;
            double localY = dx * sine + dy * cosine;
            bool inside = _tool == Tool.RectangleSelect
                ? Math.Abs(localX) <= radiusX && Math.Abs(localY) <= radiusY
                : Math.Pow(dx / radiusX, 2) + Math.Pow(dy / radiusY, 2) <= 1;
            if (inside)
                _selectedPixels[y * width + x] = true;
        }
        RefreshSelectionOverlay();
    }

    private void BeginPolygonSelection()
    {
        _polygonSelectionPoints.Clear();
        _polygonSelectionComplete = false;
        _polygonSelectionOutline.Points.Clear();
        _polygonSelectionOutline.StrokeDashArray = new DoubleCollection { 4, 2 };
        _polygonSelectionOutline.Visibility = Visibility.Collapsed;
        Array.Clear(_selectedPixels);
        RefreshSelectionOverlay();
        _selectionStatusText.Text = "Polygon: choose points";
    }

    private void AddPolygonSelectionPoint(Point point)
    {
        Point clamped = new(
            Math.Clamp(point.X, 0, Math.Max(0, _bitmap.PixelWidth - 1)),
            Math.Clamp(point.Y, 0, Math.Max(0, _bitmap.PixelHeight - 1)));
        double closeTolerance = Math.Max(1.5, 8 / _zoom.Value);
        if (_polygonSelectionPoints.Count >= 3
            && (_polygonSelectionPoints[0] - clamped).Length <= closeTolerance)
        {
            CompletePolygonSelection();
            return;
        }
        if (_polygonSelectionPoints.Count == 0
            || (_polygonSelectionPoints[^1] - clamped).Length > .5)
            _polygonSelectionPoints.Add(clamped);
        UpdatePolygonSelectionOutline(clamped, includePreviewPoint: false);
        _selectionStatusText.Text = $"Polygon: {_polygonSelectionPoints.Count} points";
    }

    private void UpdatePolygonSelectionOutline(Point previewPoint, bool includePreviewPoint)
    {
        var points = new PointCollection(_polygonSelectionPoints);
        if (includePreviewPoint)
            points.Add(previewPoint);
        _polygonSelectionOutline.Points = points;
        _polygonSelectionOutline.Visibility = points.Count > 0
            ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CompletePolygonSelection()
    {
        if (_polygonSelectionPoints.Count < 3)
            return;

        int width = _bitmap.PixelWidth;
        int height = _bitmap.PixelHeight;
        int left = Math.Max(0, (int)Math.Floor(_polygonSelectionPoints.Min(p => p.X)));
        int right = Math.Min(width - 1, (int)Math.Ceiling(_polygonSelectionPoints.Max(p => p.X)));
        int top = Math.Max(0, (int)Math.Floor(_polygonSelectionPoints.Min(p => p.Y)));
        int bottom = Math.Min(height - 1, (int)Math.Ceiling(_polygonSelectionPoints.Max(p => p.Y)));
        Array.Clear(_selectedPixels);
        for (int y = top; y <= bottom; y++)
        for (int x = left; x <= right; x++)
            if (IsPointInsidePolygon(x + .5, y + .5, _polygonSelectionPoints))
                _selectedPixels[y * width + x] = true;

        var closed = new PointCollection(_polygonSelectionPoints) { _polygonSelectionPoints[0] };
        _polygonSelectionOutline.Points = closed;
        _polygonSelectionOutline.StrokeDashArray = null;
        _polygonSelectionOutline.Visibility = Visibility.Visible;
        _polygonSelectionComplete = true;
        RefreshSelectionOverlay();
        _selectionStatusText.Text = $"Selected {_selectedPixels.Count(selected => selected):N0} pixels";
    }

    private static bool IsPointInsidePolygon(double x, double y, IReadOnlyList<Point> polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            Point a = polygon[i];
            Point b = polygon[j];
            bool crosses = (a.Y > y) != (b.Y > y)
                && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X;
            if (crosses)
                inside = !inside;
        }
        return inside;
    }

    private void CopySelectionClick(object sender, RoutedEventArgs e) => CopySelection();
    private void PasteSelectionClick(object sender, RoutedEventArgs e) => PasteSelection();
    private void ApplyPasteClick(object sender, RoutedEventArgs e) => CommitFloatingPaste();
    private void RotatePasteLeftClick(object sender, RoutedEventArgs e) => RotateFloatingPaste(-15);
    private void RotatePasteRightClick(object sender, RoutedEventArgs e) => RotateFloatingPaste(15);

    private void CopySelection()
    {
        if (_tool == Tool.PolygonSelect && !_polygonSelectionComplete
            && _polygonSelectionPoints.Count >= 3)
            CompletePolygonSelection();
        int width = _bitmap.PixelWidth;
        var selected = Enumerable.Range(0, _selectedPixels.Length)
            .Where(index => _selectedPixels[index]).ToArray();
        if (selected.Length == 0)
        {
            _selectionStatusText.Text = "Nothing is selected";
            return;
        }
        _copiedX = selected.Min(index => index % width);
        _copiedY = selected.Min(index => index / width);
        int right = selected.Max(index => index % width);
        int bottom = selected.Max(index => index / width);
        _copiedWidth = right - _copiedX + 1;
        _copiedHeight = bottom - _copiedY + 1;
        _copiedPixels = new byte[_copiedWidth * _copiedHeight * 4];
        _copiedMask = new bool[_copiedWidth * _copiedHeight];
        foreach (int sourceIndex in selected)
        {
            int sourceX = sourceIndex % width;
            int sourceY = sourceIndex / width;
            int targetIndex = (sourceY - _copiedY) * _copiedWidth + sourceX - _copiedX;
            int sourceOffset = sourceY * _stride + sourceX * 4;
            // Transparent pixels are bounding-box padding, not content. Keeping
            // them out of the paste mask prevents a moved/rotated paste from
            // cutting a transparent (dark-looking) hole in the destination.
            if (_pixels[sourceOffset + 3] == 0)
                continue;
            _copiedMask[targetIndex] = true;
            Buffer.BlockCopy(_pixels, sourceOffset, _copiedPixels, targetIndex * 4, 4);
        }
        int copiedCount = _copiedMask.Count(included => included);
        _selectionStatusText.Text = $"Copied {copiedCount:N0} visible pixels";
    }

    private void PasteSelection()
    {
        if (_copiedPixels == null || _copiedMask == null)
        {
            _selectionStatusText.Text = "Nothing has been copied";
            return;
        }
        _floatingPixels = (byte[])_copiedPixels.Clone();
        _floatingMask = (bool[])_copiedMask.Clone();
        _floatingWidth = _copiedWidth;
        _floatingHeight = _copiedHeight;
        _floatingX = _copiedX + 10;
        _floatingY = _copiedY + 10;
        RefreshFloatingImage();
        _floatingImage.Visibility = Visibility.Visible;
        _rotatePasteLeftButton.IsEnabled = true;
        _rotatePasteRightButton.IsEnabled = true;
        PositionFloatingPaste();
        _selectionStatusText.Text = "Paste ready: drag/rotate, then Enter";
    }

    private bool IsInsideFloatingPaste(Point point) =>
        point.X >= _floatingX && point.Y >= _floatingY
        && point.X < _floatingX + _floatingWidth && point.Y < _floatingY + _floatingHeight;

    private void PositionFloatingPaste()
    {
        Canvas.SetLeft(_floatingImage, _floatingX);
        Canvas.SetTop(_floatingImage, _floatingY);
    }

    private void CommitFloatingPaste()
    {
        if (_floatingPixels == null || _floatingMask == null)
            return;
        PushUndo();
        for (int y = 0; y < _floatingHeight; y++)
        for (int x = 0; x < _floatingWidth; x++)
        {
            int sourceIndex = y * _floatingWidth + x;
            int targetX = _floatingX + x;
            int targetY = _floatingY + y;
            if (!_floatingMask[sourceIndex] || targetX < 0 || targetY < 0
                || targetX >= _bitmap.PixelWidth || targetY >= _bitmap.PixelHeight)
                continue;
            Buffer.BlockCopy(_floatingPixels, sourceIndex * 4, _pixels, targetY * _stride + targetX * 4, 4);
        }
        _bitmap.WritePixels(new Int32Rect(0, 0, _bitmap.PixelWidth, _bitmap.PixelHeight), _pixels, _stride, 0);
        HasChanges = true;
        CancelFloatingPaste();
        _selectionStatusText.Text = "Paste applied";
    }

    private void CancelFloatingPaste()
    {
        _floatingPixels = null;
        _floatingMask = null;
        _floatingWidth = 0;
        _floatingHeight = 0;
        _floatingImage.Source = null;
        _floatingImage.Visibility = Visibility.Collapsed;
        _rotatePasteLeftButton.IsEnabled = false;
        _rotatePasteRightButton.IsEnabled = false;
    }

    private void RotateFloatingPaste(double degrees)
    {
        if (_floatingPixels == null || _floatingMask == null
            || _floatingWidth <= 0 || _floatingHeight <= 0)
            return;

        int oldWidth = _floatingWidth;
        int oldHeight = _floatingHeight;
        double radians = degrees * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        int newWidth = Math.Max(1, (int)Math.Ceiling(
            Math.Abs(oldWidth * cosine) + Math.Abs(oldHeight * sine)));
        int newHeight = Math.Max(1, (int)Math.Ceiling(
            Math.Abs(oldWidth * sine) + Math.Abs(oldHeight * cosine)));
        byte[] rotatedPixels = new byte[newWidth * newHeight * 4];
        bool[] rotatedMask = new bool[newWidth * newHeight];

        for (int y = 0; y < newHeight; y++)
        for (int x = 0; x < newWidth; x++)
        {
            double dx = x + .5 - newWidth / 2d;
            double dy = y + .5 - newHeight / 2d;
            int sourceX = (int)Math.Floor(cosine * dx + sine * dy + oldWidth / 2d);
            int sourceY = (int)Math.Floor(-sine * dx + cosine * dy + oldHeight / 2d);
            if (sourceX < 0 || sourceY < 0 || sourceX >= oldWidth || sourceY >= oldHeight)
                continue;
            int sourceIndex = sourceY * oldWidth + sourceX;
            if (!_floatingMask[sourceIndex])
                continue;
            int targetIndex = y * newWidth + x;
            rotatedMask[targetIndex] = true;
            Buffer.BlockCopy(_floatingPixels, sourceIndex * 4,
                rotatedPixels, targetIndex * 4, 4);
        }

        double centerX = _floatingX + oldWidth / 2d;
        double centerY = _floatingY + oldHeight / 2d;
        _floatingPixels = rotatedPixels;
        _floatingMask = rotatedMask;
        _floatingWidth = newWidth;
        _floatingHeight = newHeight;
        _floatingX = (int)Math.Round(centerX - newWidth / 2d);
        _floatingY = (int)Math.Round(centerY - newHeight / 2d);
        RefreshFloatingImage();
        PositionFloatingPaste();
        _selectionStatusText.Text = $"Floating paste rotated {degrees:+0;-0}°";
    }

    private void RefreshFloatingImage()
    {
        if (_floatingPixels == null || _floatingWidth <= 0 || _floatingHeight <= 0)
            return;
        var bitmap = new WriteableBitmap(_floatingWidth, _floatingHeight,
            _bitmap.DpiX, _bitmap.DpiY, PixelFormats.Bgra32, null);
        bitmap.WritePixels(new Int32Rect(0, 0, _floatingWidth, _floatingHeight),
            _floatingPixels, _floatingWidth * 4, 0);
        _floatingImage.Source = bitmap;
        _floatingImage.Width = _floatingWidth;
        _floatingImage.Height = _floatingHeight;
    }

    private void ApplyLine(Point from, Point to)
    {
        double distance = (to - from).Length;
        BrushShape shape = ActiveBrushShape;
        double tipSize = shape == BrushShape.Concave
            ? Math.Min(_concaveWidth.Value, _concaveHeight.Value)
            : _size.Value;
        int count = Math.Max(1, (int)Math.Ceiling(distance / Math.Max(1, tipSize / 4)));
        for (int i = 0; i <= count; i++)
        {
            double amount = (double)i / count;
            ApplyDab(new Point(from.X + (to.X - from.X) * amount, from.Y + (to.Y - from.Y) * amount));
        }
        _bitmap.WritePixels(new Int32Rect(0, 0, _bitmap.PixelWidth, _bitmap.PixelHeight), _pixels, _stride, 0);
        HasChanges = true;
    }

    private void ApplyDab(Point point)
    {
        BrushShape shape = ActiveBrushShape;
        int cx = (int)Math.Round(point.X);
        int cy = (int)Math.Round(point.Y);
        int radius = Math.Max(1, (int)Math.Round(_size.Value / 2));
        double halfWidth = shape == BrushShape.Concave
            ? _concaveWidth.Value / 2
            : radius;
        double halfHeight = shape == BrushShape.Concave
            ? _concaveHeight.Value / 2
            : radius;
        double rotation = shape == BrushShape.Concave
            ? _concaveRotation
            : _squareRotation;
        double radians = -rotation * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        double boundX = Math.Abs(cosine) * halfWidth + Math.Abs(sine) * halfHeight;
        double boundY = Math.Abs(sine) * halfWidth + Math.Abs(cosine) * halfHeight;
        int extentX = shape == BrushShape.Circle
            ? radius
            : (int)Math.Ceiling(boundX);
        int extentY = shape == BrushShape.Circle
            ? radius
            : (int)Math.Ceiling(boundY);
        for (int y = Math.Max(0, cy - extentY); y <= Math.Min(_bitmap.PixelHeight - 1, cy + extentY); y++)
        for (int x = Math.Max(0, cx - extentX); x <= Math.Min(_bitmap.PixelWidth - 1, cx + extentX); x++)
        {
            int dx = x - cx;
            int dy = y - cy;
            if (shape == BrushShape.Circle && dx * dx + dy * dy > radius * radius)
            {
                continue;
            }
            double localX = dx * cosine - dy * sine;
            double localY = dx * sine + dy * cosine;
            if (shape == BrushShape.Square)
            {
                if (Math.Abs(localX) > radius || Math.Abs(localY) > radius)
                {
                    continue;
                }
            }
            if (shape == BrushShape.Concave)
            {
                if (_concaveFlipHorizontal)
                {
                    localX = -localX;
                }
                if (_concaveFlipVertical)
                {
                    localY = -localY;
                }
                if (Math.Abs(localX) > halfWidth || Math.Abs(localY) > halfHeight)
                {
                    continue;
                }
                double notchX = localX - halfWidth;
                double normalizedNotchX = notchX / halfWidth;
                double normalizedNotchY = localY / halfHeight;
                if (
                    normalizedNotchX * normalizedNotchX
                    + normalizedNotchY * normalizedNotchY
                    < 1
                )
                {
                    continue;
                }
            }
            int offset = y * _stride + x * 4;
            if (
                shape == BrushShape.Concave
                || _tool is Tool.Eraser or Tool.ConcaveEraser
            )
            {
                _pixels[offset] = 0;
                _pixels[offset + 1] = 0;
                _pixels[offset + 2] = 0;
                _pixels[offset + 3] = 0;
            }
            else if (_tool == Tool.Pencil)
            {
                _pixels[offset] = _color.B;
                _pixels[offset + 1] = _color.G;
                _pixels[offset + 2] = _color.R;
                _pixels[offset + 3] = _color.A;
            }
            else if (_tool == Tool.Repair)
            {
                Repair(offset, cx, cy, dx, dy, radius);
            }
        }
    }

    private void Repair(int target, int cx, int cy, int dx, int dy, int radius)
    {
        double length = Math.Sqrt(dx * dx + dy * dy);
        double ux = length < .5 ? 1 : dx / length, uy = length < .5 ? 0 : dy / length;
        int sx = Math.Clamp((int)Math.Round(cx + ux * (radius + 2)), 0, _bitmap.PixelWidth - 1);
        int sy = Math.Clamp((int)Math.Round(cy + uy * (radius + 2)), 0, _bitmap.PixelHeight - 1);
        int b = 0, g = 0, r = 0, a = 0, count = 0;
        for (int oy = -1; oy <= 1; oy++)
        for (int ox = -1; ox <= 1; ox++)
        {
            int sample = Math.Clamp(sy + oy, 0, _bitmap.PixelHeight - 1) * _stride
                + Math.Clamp(sx + ox, 0, _bitmap.PixelWidth - 1) * 4;
            if (_pixels[sample + 3] == 0) continue;
            b += _pixels[sample]; g += _pixels[sample + 1]; r += _pixels[sample + 2]; a += _pixels[sample + 3]; count++;
        }
        if (count == 0) return;
        _pixels[target] = (byte)(b / count); _pixels[target + 1] = (byte)(g / count);
        _pixels[target + 2] = (byte)(r / count); _pixels[target + 3] = (byte)(a / count);
    }
}
