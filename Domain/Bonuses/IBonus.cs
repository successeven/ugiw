using System.Windows.Shapes;

namespace Ugiw.Domain.Bonuses;

public interface IBonus
{
    BonusType Type { get; }
    
    Shape BonusShape { get; }

    BonusActivation Activate(Board board, CellPosition origin);
}

