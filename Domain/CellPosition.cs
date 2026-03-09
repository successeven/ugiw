namespace Ugiw.Domain;

public readonly record struct CellPosition(int Row, int Column)
{
    public override string ToString() => $"({Row},{Column})";
}

