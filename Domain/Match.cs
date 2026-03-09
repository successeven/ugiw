namespace Ugiw.Domain;

public class Match
{
    public GemColor Color { get; }
    public MatchOrientation Orientation { get; }
    public IReadOnlyList<CellPosition> Positions { get; }

    public Match(GemColor color, MatchOrientation orientation, IReadOnlyList<CellPosition> positions)
    {
        if (positions is null) 
            throw new ArgumentNullException(nameof(positions));
        if (positions.Count < 3) 
            throw new ArgumentException("Матч должен содержать минимум 3 позиции.", nameof(positions));

        Color = color;
        Orientation = orientation;
        Positions = positions;
    }
}

