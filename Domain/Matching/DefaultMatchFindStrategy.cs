namespace Ugiw.Domain.Matching;

public sealed class DefaultMatchFindStrategy : IMatchFindStrategy
{
    public IReadOnlyList<Match> FindMatches(Board board)
    {
        if (board is null) 
            throw new ArgumentNullException(nameof(board));

        var matches = new List<Match>();

        FindHorizontal(board, matches);
        FindVertical(board, matches);

        return matches;
    }

    private static void FindHorizontal(Board board, List<Match> matches)
    {
        for (var r = 0; r < board.Rows; r++)
        {
            var runColor = (GemColor?)null;
            var runStart = 0;
            var runLength = 0;

            for (var c = 0; c < board.Columns; c++)
            {
                var gem = board[r, c].Gem;
                var color = gem?.Color;

                if (color is null)
                {
                    FlushRunIfNeeded(r, runStart, runLength, runColor, MatchOrientation.Horizontal, matches);
                    runColor = null;
                    runLength = 0;
                    continue;
                }

                if (runColor is null || color.Value != runColor.Value)
                {
                    FlushRunIfNeeded(r, runStart, runLength, runColor, MatchOrientation.Horizontal, matches);
                    runColor = color.Value;
                    runStart = c;
                    runLength = 1;
                }
                else
                {
                    runLength++;
                }
            }

            FlushRunIfNeeded(r, runStart, runLength, runColor, MatchOrientation.Horizontal, matches);
        }
    }

    private static void FindVertical(Board board, List<Match> matches)
    {
        for (var c = 0; c < board.Columns; c++)
        {
            var runColor = (GemColor?)null;
            var runStart = 0;
            var runLength = 0;

            for (var r = 0; r < board.Rows; r++)
            {
                var gem = board[r, c].Gem;
                var color = gem?.Color;

                if (color is null)
                {
                    FlushRunIfNeeded(c, runStart, runLength, runColor, MatchOrientation.Vertical, matches);
                    runColor = null;
                    runLength = 0;
                    continue;
                }

                if (runColor is null || color.Value != runColor.Value)
                {
                    FlushRunIfNeeded(c, runStart, runLength, runColor, MatchOrientation.Vertical, matches);
                    runColor = color.Value;
                    runStart = r;
                    runLength = 1;
                }
                else
                {
                    runLength++;
                }
            }

            FlushRunIfNeeded(c, runStart, runLength, runColor, MatchOrientation.Vertical, matches);
        }
    }

    private static void FlushRunIfNeeded(
        int fixedIndex,
        int runStart,
        int runLength,
        GemColor? runColor,
        MatchOrientation orientation,
        List<Match> matches)
    {
        if (runColor is null || runLength < 3)
            return;

        var positions = new List<CellPosition>(capacity: runLength);

        for (var i = 0; i < runLength; i++)
        {
            var row = orientation == MatchOrientation.Horizontal ? fixedIndex : runStart + i;
            var col = orientation == MatchOrientation.Horizontal ? runStart + i : fixedIndex;
            positions.Add(new CellPosition(row, col));
        }

        matches.Add(new Match(runColor.Value, orientation, positions));
    }
}

