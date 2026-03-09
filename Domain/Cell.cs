namespace Ugiw.Domain;

public sealed class Cell
{
    public CellPosition Position { get; }
    public Gem? Gem { get; private set; }

    public int Row => Position.Row;
    public int Column => Position.Column;

    public Cell(CellPosition position, Gem? gem = null)
    {
        Position = position;
        Gem = gem;
    }

    public void SetGem(Gem? gem) => Gem = gem;
}

