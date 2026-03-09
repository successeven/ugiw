using System.Windows.Media;
using System.Windows.Shapes;

namespace Ugiw.Domain.Bonuses;

public sealed class BombBonus : BonusBase
{
    public BombBonus() : base(BonusType.Bomb)
    {
    }

    public override Shape BonusShape => 
        new Path
        {
            Fill = Brushes.DimGray,
            Stretch = Stretch.Fill,
            Data = Geometry.Parse(
                "M 0.5,0.2 " +
                "A 0.3,0.3 0 1 1 0.49,0.2 Z " +

                "M 0.4,0.2 L 0.6,0.2 L 0.6,0.28 L 0.4,0.28 Z " +

                "M 0.5,0.2 C 0.55,0.1 0.65,0.1 0.7,0.05"
            )
        };

    public override BonusActivation Activate(Board board, CellPosition origin)
    {
        if (board is null) 
            throw new ArgumentNullException(nameof(board));

        var positions = new List<CellPosition>(9);

        for (var dr = -1; dr <= 1; dr++)
            for (var dc = -1; dc <= 1; dc++)
            {
                var p = new CellPosition(origin.Row + dr, origin.Column + dc);
                if (board.IsInside(p)) 
                    positions.Add(p);
            }

        return new BonusActivation(
            ImmediateDestruction: [],
            DelayedDestructions: new[] { new DelayedDestruction(DelayMs: 250, Origin: origin, Positions: positions) },
            Rays: []);
    }
}

