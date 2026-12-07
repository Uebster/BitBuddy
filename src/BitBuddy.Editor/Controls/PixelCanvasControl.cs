using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace BitBuddy.Editor.Controls;

public sealed class PixelCanvasControl : FrameworkElement
{
    public const int PixelWidth = 66;
    public const int PixelHeight = 80;
    public const int PixelCount = PixelWidth * PixelHeight;

    private static readonly Brush CanvasBrush = CreateFrozenBrush(Color.FromRgb(20, 24, 31));
    private static readonly Brush CheckerBrush = CreateFrozenBrush(Color.FromRgb(27, 32, 40));
    private static readonly Pen GridPen = CreateFrozenPen(Color.FromArgb(120, 104, 119, 137));
    private static readonly Dictionary<Color, Brush> BrushCache = [];

    private readonly Color?[] _pixels = new Color?[PixelCount];
    private readonly Stack<Color?[]> _undo = [];
    private readonly Stack<Color?[]> _redo = [];
    private Color _drawingColor = Colors.Black;
    private Color?[]? _strokeSnapshot;
    private bool _isDrawing;
    private bool _eraseStroke;
    private bool _eraserMode;
    private bool _fillMode;

    public event EventHandler? PixelsChanged;

    public int ColoredPixelCount => _pixels.Count(pixel => pixel.HasValue);

    public PixelCanvasControl()
    {
        Focusable = true;
        Cursor = Cursors.Pen;
        SnapsToDevicePixels = true;
    }

    public void SetDrawingColor(Color color)
    {
        _drawingColor = color;
    }

    public void SetPencilMode()
    {
        _eraserMode = false;
        _fillMode = false;
        Cursor = Cursors.Pen;
    }

    public void SetEraserMode(bool enabled)
    {
        _eraserMode = enabled;
        _fillMode = false;
        Cursor = enabled ? Cursors.Cross : Cursors.Pen;
    }

    public void SetFillMode()
    {
        _eraserMode = false;
        _fillMode = true;
        Cursor = Cursors.Hand;
    }

    public Color?[] CopyPixels() => (Color?[])_pixels.Clone();

    public void LoadPixels(Color?[] pixels)
    {
        if (pixels.Length != PixelCount)
        {
            throw new ArgumentException($"A pixel canvas must contain exactly {PixelCount} cells.", nameof(pixels));
        }

        Array.Copy(pixels, _pixels, PixelCount);
        _undo.Clear();
        _redo.Clear();
        InvalidateVisual();
        PixelsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        if (_pixels.All(pixel => !pixel.HasValue))
        {
            return;
        }

        _undo.Push(CopyPixels());
        _redo.Clear();
        Array.Clear(_pixels);
        NotifyPixelsChanged();
    }

    public void Undo()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        _redo.Push(CopyPixels());
        Array.Copy(_undo.Pop(), _pixels, PixelCount);
        NotifyPixelsChanged();
    }

    public void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        _undo.Push(CopyPixels());
        Array.Copy(_redo.Pop(), _pixels, PixelCount);
        NotifyPixelsChanged();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        var cellWidth = ActualWidth / PixelWidth;
        var cellHeight = ActualHeight / PixelHeight;
        drawingContext.DrawRectangle(CanvasBrush, null, new Rect(0, 0, ActualWidth, ActualHeight));

        for (var y = 0; y < PixelHeight; y++)
        {
            for (var x = 0; x < PixelWidth; x++)
            {
                if ((x + y) % 2 == 0)
                {
                    drawingContext.DrawRectangle(
                        CheckerBrush,
                        null,
                        new Rect(x * cellWidth, y * cellHeight, cellWidth, cellHeight));
                }

                var color = _pixels[(y * PixelWidth) + x];
                if (color.HasValue)
                {
                    drawingContext.DrawRectangle(
                        GetBrush(color.Value),
                        null,
                        new Rect(x * cellWidth, y * cellHeight, cellWidth, cellHeight));
                }
            }
        }

        if (cellWidth >= 3 && cellHeight >= 3)
        {
            for (var x = 0; x <= PixelWidth; x++)
            {
                var lineX = Math.Min(x * cellWidth, ActualWidth);
                drawingContext.DrawLine(GridPen, new Point(lineX, 0), new Point(lineX, ActualHeight));
            }

            for (var y = 0; y <= PixelHeight; y++)
            {
                var lineY = Math.Min(y * cellHeight, ActualHeight);
                drawingContext.DrawLine(GridPen, new Point(0, lineY), new Point(ActualWidth, lineY));
            }
        }
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.ChangedButton is not (MouseButton.Left or MouseButton.Right))
        {
            return;
        }

        if (e.ChangedButton == MouseButton.Left && _fillMode)
        {
            FillAt(e.GetPosition(this));
            e.Handled = true;
            return;
        }

        _isDrawing = true;
        _eraseStroke = e.ChangedButton == MouseButton.Right || _eraserMode;
        _strokeSnapshot = null;
        CaptureMouse();
        PaintAt(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_isDrawing)
        {
            PaintAt(e.GetPosition(this));
            e.Handled = true;
        }
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isDrawing && e.ChangedButton is MouseButton.Left or MouseButton.Right)
        {
            _isDrawing = false;
            ReleaseMouseCapture();

            if (_strokeSnapshot is not null)
            {
                _undo.Push(_strokeSnapshot);
                _redo.Clear();
                _strokeSnapshot = null;
            }

            e.Handled = true;
        }
    }

    private void PaintAt(Point position)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 ||
            position.X < 0 || position.Y < 0 ||
            position.X >= ActualWidth || position.Y >= ActualHeight)
        {
            return;
        }

        var x = (int)(position.X / (ActualWidth / PixelWidth));
        var y = (int)(position.Y / (ActualHeight / PixelHeight));
        var index = (y * PixelWidth) + x;
        Color? nextColor = _eraseStroke ? null : _drawingColor;
        if (_pixels[index] == nextColor)
        {
            return;
        }

        _strokeSnapshot ??= CopyPixels();
        _pixels[index] = nextColor;
        InvalidateVisual();
        PixelsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void FillAt(Point position)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 ||
            position.X < 0 || position.Y < 0 ||
            position.X >= ActualWidth || position.Y >= ActualHeight)
        {
            return;
        }

        var x = (int)(position.X / (ActualWidth / PixelWidth));
        var y = (int)(position.Y / (ActualHeight / PixelHeight));
        var startIndex = (y * PixelWidth) + x;
        var targetColor = _pixels[startIndex];
        if (targetColor == _drawingColor)
        {
            return;
        }

        var snapshot = CopyPixels();
        var pending = new Stack<int>();
        pending.Push(startIndex);

        while (pending.TryPop(out var index))
        {
            if (_pixels[index] != targetColor)
            {
                continue;
            }

            _pixels[index] = _drawingColor;
            var pixelX = index % PixelWidth;
            var pixelY = index / PixelWidth;
            if (pixelX > 0)
            {
                pending.Push(index - 1);
            }

            if (pixelX < PixelWidth - 1)
            {
                pending.Push(index + 1);
            }

            if (pixelY > 0)
            {
                pending.Push(index - PixelWidth);
            }

            if (pixelY < PixelHeight - 1)
            {
                pending.Push(index + PixelWidth);
            }
        }

        _undo.Push(snapshot);
        _redo.Clear();
        NotifyPixelsChanged();
    }

    private void NotifyPixelsChanged()
    {
        InvalidateVisual();
        PixelsChanged?.Invoke(this, EventArgs.Empty);
    }

    private static Brush GetBrush(Color color)
    {
        if (!BrushCache.TryGetValue(color, out var brush))
        {
            brush = CreateFrozenBrush(color);
            BrushCache[color] = brush;
        }

        return brush;
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen CreateFrozenPen(Color color)
    {
        var pen = new Pen(CreateFrozenBrush(color), 1);
        pen.Freeze();
        return pen;
    }
}
