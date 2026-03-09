using System.Drawing;
using System.Windows.Media;
using System.Windows.Shapes;
using Brushes = System.Windows.Media.Brushes;
using Point = System.Windows.Point;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace Ugiw.Domain.Bonuses;

public sealed class LineBonus : BonusBase
{
    public MatchOrientation Orientation { get; }

    public LineBonus(MatchOrientation orientation)
        : base(BonusType.Line)
    {
        Orientation = orientation;
    }

    public override Shape BonusShape =>
        Orientation == MatchOrientation.Horizontal
            ? CreateShapeHor()
            : CreateShapeVer();

    private static Geometry GetGeometry =>
        Geometry.Parse(
            "M 0,0.5 " +
            "L 0.25,0.15 " +
            "L 0.25,0.35 " +
            "L 0.75,0.35 " +
            "L 0.75,0.15 " +
            "L 1,0.5 " +
            "L 0.75,0.85 " +
            "L 0.75,0.65 " +
            "L 0.25,0.65 " +
            "L 0.25,0.85 Z"
        );

    private Shape CreateShapeHor() =>
        new Path
        {
            Fill = Brushes.DimGray,
            Data = GetGeometry,
            Stretch = Stretch.Fill
        };

    private  Shape CreateShapeVer() =>
        new Path
        {
            Fill = Brushes.DimGray,
            Data = GetGeometry,
            Stretch = Stretch.Fill,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new RotateTransform(90)
        };


    public override BonusActivation Activate(Board board, CellPosition origin)
    {
        if (board is null)
            throw new ArgumentNullException(nameof(board));

        var pathA = new List<CellPosition>();
        var pathB = new List<CellPosition>();

        if (Orientation == MatchOrientation.Horizontal)
        {
            for (var c = origin.Column - 1; c >= 0; c--)
                pathA.Add(new CellPosition(origin.Row, c));
            for (var c = origin.Column + 1; c < board.Columns; c++)
                pathB.Add(new CellPosition(origin.Row, c));
        }
        else
        {
            for (var r = origin.Row - 1; r >= 0; r--)
                pathA.Add(new CellPosition(r, origin.Column));
            for (var r = origin.Row + 1; r < board.Rows; r++)
                pathB.Add(new CellPosition(r, origin.Column));
        }

        // Два разрушителя в противоположных направлениях.
        var rayA = new DestroyerRay(origin, Orientation, pathA);
        var rayB = new DestroyerRay(origin, Orientation, pathB);

        return new BonusActivation(
            ImmediateDestruction: pathA.Concat(pathB).ToArray(),
            DelayedDestructions: Array.Empty<DelayedDestruction>(),
            Rays: [rayA, rayB]);
    }
}