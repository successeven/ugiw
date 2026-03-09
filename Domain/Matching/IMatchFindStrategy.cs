namespace Ugiw.Domain.Matching;

public interface IMatchFindStrategy
{
    IReadOnlyList<Match> FindMatches(Board board);
}

