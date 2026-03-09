using System.Collections;

namespace Ugiw.Domain;

public sealed class Board : IEnumerable<Cell>
{
    private readonly Cell[,] _cells;

    public int Rows { get; }
    public int Columns { get; }

    public Board(int rows, int columns)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rows);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);

        Rows = rows;
        Columns = columns;
        _cells = new Cell[rows, columns];

        for (var r = 0; r < rows; r++)
            for (var c = 0; c < columns; c++)
                _cells[r, c] = new Cell(new CellPosition(r, c));
    }

    public Cell this[int row, int column] => _cells[row, column];

    public bool IsInside(CellPosition pos) =>
        pos.Row >= 0 && pos.Row < Rows && pos.Column >= 0 && pos.Column < Columns;

    public Cell GetCell(CellPosition pos)
    {
        if (!IsInside(pos)) 
            throw new ArgumentOutOfRangeException(nameof(pos), $"Позиция вне доски: {pos}");
        
        return _cells[pos.Row, pos.Column];
    }

    public void SetGem(CellPosition pos, Gem? gem) => GetCell(pos).SetGem(gem);

    public void Swap(CellPosition a, CellPosition b)
    {
        if (!IsInside(a)) 
            throw new ArgumentOutOfRangeException(nameof(a));
        if (!IsInside(b)) 
            throw new ArgumentOutOfRangeException(nameof(b));

        var cellA = GetCell(a);
        var cellB = GetCell(b);
        var tmp = cellA.Gem;
        cellA.SetGem(cellB.Gem);
        cellB.SetGem(tmp);
    }

    public static bool AreAdjacent(CellPosition a, CellPosition b)
    {
        var dr = Math.Abs(a.Row - b.Row);
        var dc = Math.Abs(a.Column - b.Column);
        return (dr == 1 && dc == 0) || (dr == 0 && dc == 1);
    }

    public IEnumerator<Cell> GetEnumerator()
    {
        for (var r = 0; r < Rows; r++)
        for (var c = 0; c < Columns; c++)
            yield return _cells[r, c];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}