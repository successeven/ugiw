using System.Windows.Shapes;
using Ugiw.Domain.Bonuses;

namespace Ugiw.Domain;

public sealed class BoardSnapshot
{
    public IReadOnlyDictionary<GemId, CellPosition> GemPositions { get; }
    public IReadOnlyDictionary<GemId, GemSnapshot> Gems { get; }

    private BoardSnapshot(Dictionary<GemId, CellPosition> gemPositions, Dictionary<GemId, GemSnapshot> gems)
    {
        GemPositions = gemPositions;
        Gems = gems;
    }

    public static BoardSnapshot FromBoard(Board board)
    {
        if (board is null) 
            throw new ArgumentNullException(nameof(board));

        var dict = new Dictionary<GemId, CellPosition>();
        var gems = new Dictionary<GemId, GemSnapshot>();

        for (var r = 0; r < board.Rows; r++)
            for (var c = 0; c < board.Columns; c++)
            {
                var gem = board[r, c].Gem;
                if (gem is null) continue;
                dict[gem.Id] = new CellPosition(r, c);
                gems[gem.Id] = GemSnapshot.FromGem(gem);
            }

        return new BoardSnapshot(dict, gems);
    }
}

public readonly record struct GemSnapshot(GemColor Color, BonusSnapshot? Bonus)
{
    public static GemSnapshot FromGem(Gem gem)
    {
        if (gem.Bonus is null) return new GemSnapshot(gem.Color, null);

        return gem.Bonus switch
        {
            LineBonus lb => 
                new GemSnapshot(gem.Color, new BonusSnapshot(BonusType.Line, lb.Orientation, lb.BonusShape)),
            BombBonus bb => 
                new GemSnapshot(gem.Color, new BonusSnapshot(BonusType.Bomb, null, bb.BonusShape)),
            _ => new GemSnapshot(gem.Color, new BonusSnapshot(gem.Bonus.Type, null, null)),
        };
    }
}

public readonly record struct BonusSnapshot(BonusType Type, MatchOrientation? Orientation, Shape? Shape );

