using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Ugiw.Domain;

namespace Ugiw.Presentation;

public sealed class WpfBoardRenderer
{
    public const int Rows = 8;
    public const int Columns = 8;
    public const double BoardSize = 512;
    public const double CellSize = BoardSize / Columns;

    private readonly Canvas _canvas;

    public WpfBoardRenderer(Canvas canvas)
    {
        _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        _canvas.Width = BoardSize;
        _canvas.Height = BoardSize;
        _canvas.Background = Brushes.Transparent;
    }

    public void Render(Board board, CellPosition? selected)
    {
        _canvas.Children.Clear();

        DrawGrid();

        for (var r = 0; r < board.Rows; r++)
        for (var c = 0; c < board.Columns; c++)
        {
            var gem = board[r, c].Gem;
            if (gem is null) continue;

            var pos = new CellPosition(r, c);
            var element = CreateGemElement(gem.Color, selected is not null && selected.Value.Equals(pos));
            Canvas.SetLeft(element, c * CellSize);
            Canvas.SetTop(element, r * CellSize);
            _canvas.Children.Add(element);
        }
    }

    private void DrawGrid()
    {
        var gridBrush = new SolidColorBrush(Color.FromRgb(0x2A, 0x2D, 0x33));
        gridBrush.Freeze();

        for (var i = 0; i <= Rows; i++)
        {
            var y = i * CellSize;
            _canvas.Children.Add(new Line
            {
                X1 = 0,
                Y1 = y,
                X2 = BoardSize,
                Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = 1
            });
        }

        for (var i = 0; i <= Columns; i++)
        {
            var x = i * CellSize;
            _canvas.Children.Add(new Line
            {
                X1 = x,
                Y1 = 0,
                X2 = x,
                Y2 = BoardSize,
                Stroke = gridBrush,
                StrokeThickness = 1
            });
        }
    }

    private static UIElement CreateGemElement(GemColor color, bool isSelected)
    {
        var stroke = new SolidColorBrush(Color.FromRgb(0x11, 0x12, 0x15));
        stroke.Freeze();

        var fill = new SolidColorBrush(ToMediaColor(color));
        fill.Freeze();

        Shape shape = color switch
        {
            GemColor.Red => new Ellipse(),
            GemColor.Green => new Rectangle { RadiusX = 10, RadiusY = 10 },
            GemColor.Blue => CreateDiamond(),
            GemColor.Yellow => CreateTriangle(),
            GemColor.Purple => CreateHexagon(),
            _ => new Ellipse(),
        };

        shape.Width = CellSize * 0.78;
        shape.Height = CellSize * 0.78;
        shape.Fill = fill;
        shape.Stroke = stroke;
        shape.StrokeThickness = 2;

        var container = new Border
        {
            Width = CellSize,
            Height = CellSize,
            Child = new Viewbox { Child = shape, Stretch = Stretch.Uniform },
        };

        if (isSelected)
        {
            container.Background = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255));
            container.BorderBrush = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));
            container.BorderThickness = new Thickness(2);
        }

        return container;
    }

    private static Color ToMediaColor(GemColor color) =>
        color switch
        {
            GemColor.Red => Color.FromRgb(0xE7, 0x4C, 0x3C),
            GemColor.Green => Color.FromRgb(0x2E, 0xCC, 0x71),
            GemColor.Blue => Color.FromRgb(0x34, 0x98, 0xDB),
            GemColor.Yellow => Color.FromRgb(0xF1, 0xC4, 0x0F),
            GemColor.Purple => Color.FromRgb(0x9B, 0x59, 0xB6),
            GemColor.Orange => Color.FromRgb(0xE6, 0x7E, 0x22),
            _ => Color.FromRgb(0xBD, 0xC3, 0xC7),
        };

    private static Shape CreateDiamond()
    {
        return new Path
        {
            Data = Geometry.Parse("M 0.5,0 L 1,0.5 L 0.5,1 L 0,0.5 Z"),
            Stretch = Stretch.Fill
        };
    }

    private static Shape CreateTriangle()
    {
        return new Path
        {
            Data = Geometry.Parse("M 0.5,0 L 1,1 L 0,1 Z"),
            Stretch = Stretch.Fill
        };
    }

    private static Shape CreateHexagon()
    {
        return new Path
        {
            Data = Geometry.Parse("M 0.25,0 L 0.75,0 L 1,0.5 L 0.75,1 L 0.25,1 L 0,0.5 Z"),
            Stretch = Stretch.Fill
        };
    }
}

