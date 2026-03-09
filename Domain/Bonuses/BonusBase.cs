using System.Windows.Shapes;

namespace Ugiw.Domain.Bonuses;

public abstract class BonusBase : IBonus
{
    public BonusType Type { get; }
    
    public abstract Shape BonusShape { get; }

    protected BonusBase(BonusType type)
    {
        if (type == BonusType.None)
            throw new ArgumentException("BonusType.None нельзя использовать для реального бонуса.", nameof(type));

        Type = type;
    }

    public abstract BonusActivation Activate(Board board, CellPosition origin);
}

