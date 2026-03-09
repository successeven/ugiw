using Ugiw.Domain;
using Ugiw.Domain.Bonuses;
using Ugiw.Domain.Matching;

namespace Ugiw.Game;

public sealed class GameLoop
{
    private readonly IMatchFindStrategy _matchFindStrategy;
    private readonly BonusFactory _bonusFactory;
    private readonly Random _random;

    private GemColor[] _palette = Array.Empty<GemColor>();
    private int _nextGemId = 1;

    public Board? Board { get; private set; }

    public GameLoop(IMatchFindStrategy matchFindStrategy, BonusFactory bonusFactory)
    {
        _matchFindStrategy = matchFindStrategy ?? throw new ArgumentNullException(nameof(matchFindStrategy));
        _bonusFactory = bonusFactory ?? throw new ArgumentNullException(nameof(bonusFactory));
        _random = Random.Shared;
    }

    public void InitializeNewGame(int rows, int columns, int paletteSize = 6)
    {
        if (paletteSize <= 0) 
            throw new ArgumentOutOfRangeException(nameof(paletteSize));

        var allColors = Enum.GetValues<GemColor>();
        if (paletteSize > allColors.Length)
            throw new ArgumentOutOfRangeException(nameof(paletteSize), $"paletteSize больше доступных цветов: {allColors.Length}");

        _palette = allColors.Take(paletteSize).ToArray();
        Board = new Board(rows, columns);

        foreach (var cell in Board)
            cell.SetGem(CreateRandomGem());

        ResolveAllMatches(lastMoved: null, allowBonusCreation: false, score: null, raysOut: null, delayedOut: null, timelineOut: null);
    }

    public SwapOutcome TrySwap(CellPosition first, CellPosition second)
    {
        if (Board is null) 
            throw new InvalidOperationException("Игра не инициализирована");

        if (!Board.AreAdjacent(first, second))
            return new SwapOutcome(false, 0, [], [], []);

        var timeline = new List<BoardSnapshot>();
        Board.Swap(first, second);
        timeline.Add(BoardSnapshot.FromBoard(Board));

        var matches = _matchFindStrategy.FindMatches(Board);
        if (matches.Count == 0)
        {
            Board.Swap(first, second);
            return new SwapOutcome(false, 0, [], [], []);
        }

        // Где будет бонус
        var useSecond = matches.Any(m => m.Positions.Contains(second));
        var useFirst = matches.Any(m => m.Positions.Contains(first));
        var bonusAnchor = useSecond || !useFirst ? second : first;

        var scoreDelta = 0;
        var rays = new List<DestroyerRay>();
        var delayed = new List<DelayedDestruction>();

        ResolveAllMatches(lastMoved: bonusAnchor, allowBonusCreation: true, score: v => scoreDelta += v, raysOut: rays, delayedOut: delayed, timelineOut: timeline);
        return new SwapOutcome(true, scoreDelta, timeline, rays, delayed);
    }

    private GemColor RandomColor() => _palette[_random.Next(_palette.Length)];

    private Gem CreateRandomGem() => new(new GemId(_nextGemId++), RandomColor());

    private void ResolveAllMatches(
        CellPosition? lastMoved,
        bool allowBonusCreation,
        Action<int>? score,
        List<DestroyerRay>? raysOut,
        List<DelayedDestruction>? delayedOut,
        List<BoardSnapshot>? timelineOut)
    {
        if (Board is null) 
            return;

        var canCreateBonus = allowBonusCreation && lastMoved is not null;

        while (true)
        {
            var matches = _matchFindStrategy.FindMatches(Board);
            if (matches.Count == 0) 
                break;

            var createdBonus = canCreateBonus ? DetermineBonusToCreate(matches, lastMoved!.Value) : null;
            if (createdBonus is not null)
            {
                var gem = Board.GetCell(createdBonus.Position).Gem;
                if (gem is not null)
                    gem.SetBonus(createdBonus.Bonus); 
            }

            canCreateBonus = false;

            var toDestroy = new HashSet<CellPosition>();
            foreach (var match in matches)
                foreach (var pos in match.Positions)
                    toDestroy.Add(pos);

            if (createdBonus is not null)
                toDestroy.Remove(createdBonus.Position);

            TryActivateBonuses(toDestroy, raysOut, delayedOut);

            if (toDestroy.Count > 0)
                score?.Invoke(toDestroy.Count);

            foreach (var pos in toDestroy)
                Board.SetGem(pos, null);

            timelineOut?.Add(BoardSnapshot.FromBoard(Board)); // after destroy

            ApplyGravity();
            timelineOut?.Add(BoardSnapshot.FromBoard(Board)); // after gravity

            Refill();
            timelineOut?.Add(BoardSnapshot.FromBoard(Board)); // after refill
        }
    }

    private void TryActivateBonuses(
        HashSet<CellPosition> toDestroy,
        List<DestroyerRay>? raysOut,
        List<DelayedDestruction>? delayedOut)
    {
        if (Board is null) return;

        var queue = new Queue<CellPosition>();
        var activated = new HashSet<CellPosition>();

        foreach (var pos in toDestroy)
        {
            var gem = Board.GetCell(pos).Gem;
            if (gem?.Bonus is not null)
                queue.Enqueue(pos);
        }

        while (queue.Count > 0)
        {
            var origin = queue.Dequeue();
            if (!activated.Add(origin)) continue;

            var gem = Board.GetCell(origin).Gem;
            var bonus = gem?.Bonus;
            if (bonus is null) continue;

            var activation = bonus.Activate(Board, origin);

            if (activation.Rays.Count > 0)
                raysOut?.AddRange(activation.Rays);

            foreach (var p in activation.ImmediateDestruction)
            {
                if (!Board.IsInside(p)) continue;
                if (toDestroy.Add(p))
                {
                    var g = Board.GetCell(p).Gem;
                    if (g?.Bonus is not null)
                        queue.Enqueue(p);
                }
            }

            foreach (var delayed in activation.DelayedDestructions)
            {
                delayedOut?.Add(delayed);
                foreach (var p in delayed.Positions)
                {
                    if (!Board.IsInside(p)) continue;
                    if (toDestroy.Add(p))
                    {
                        var g = Board.GetCell(p).Gem;
                        if (g?.Bonus is not null)
                            queue.Enqueue(p);
                    }
                }
            }
        }
    }

    private CreatedBonus? DetermineBonusToCreate(IReadOnlyList<Match> matches, CellPosition lastMoved)
    {
        if (Board is null) return null;

        var horizontal = new HashSet<CellPosition>();
        var vertical = new HashSet<CellPosition>();

        foreach (var m in matches)
        {
            var dict = m.Orientation == MatchOrientation.Horizontal 
                ? horizontal 
                : vertical;
            
            foreach (var p in m.Positions)
                dict.Add(p);
        }

        // 1) Пересечение горизонтального и вертикального матчей => Bomb на пересечении.
        foreach (var horCellPos in horizontal)
        {
            if (!vertical.Contains(horCellPos))
                continue;

            // приоритетно используем пересечение, если оно совпадает с lastMoved
            if (horCellPos.Equals(lastMoved))
                return new CreatedBonus(horCellPos, _bonusFactory.CreateBomb());
        }

        foreach (var horCellPos in horizontal)
        {
            if (!vertical.Contains(horCellPos))
                continue;
            
            return new CreatedBonus(horCellPos, _bonusFactory.CreateBomb());
        }

        // 2) 5+ в ряд => Bomb, НО только если lastMoved участвует в соответствующем матче.
        var match5 = matches
            .Where(m => m.Positions.Count >= 5)
            .FirstOrDefault(m => m.Positions.Contains(lastMoved));
        if (match5 is not null)
            return new CreatedBonus(lastMoved, _bonusFactory.CreateBomb());

        // 3) 4 в ряд => Line, аналогично — только если lastMoved входит в этот матч.
        var match4 = matches
            .Where(m => m.Positions.Count == 4)
            .FirstOrDefault(m => m.Positions.Contains(lastMoved));
        
        if (match4 is not null)
            return new CreatedBonus(lastMoved, _bonusFactory.CreateLine(match4.Orientation));

        return null;
    }

    private void ApplyGravity()
    {
        if (Board is null) 
            return;

        for (var c = 0; c < Board.Columns; c++)
        {
            var writeRow = Board.Rows - 1;

            for (var r = Board.Rows - 1; r >= 0; r--)
            {
                var gem = Board[r, c].Gem;
                if (gem is null) 
                    continue;

                if (writeRow != r)
                {
                    Board[writeRow, c].SetGem(gem);
                    Board[r, c].SetGem(null);
                }

                writeRow--;
            }
        }
    }

    private void Refill()
    {
        if (Board is null) 
            return;

        for (var c = 0; c < Board.Columns; c++)
            for (var r = 0; r < Board.Rows; r++)
            {
                if (Board[r, c].Gem is null)
                    Board[r, c].SetGem(CreateRandomGem());
            }
    }
}

public readonly record struct SwapOutcome(
    bool Accepted,
    int ScoreDelta,
    IReadOnlyList<BoardSnapshot> Timeline,
    IReadOnlyList<DestroyerRay> Rays,
    IReadOnlyList<DelayedDestruction> DelayedDestructions);

internal sealed record CreatedBonus(CellPosition Position, IBonus Bonus);

