namespace Ugiw.Domain.Bonuses;

public record BonusActivation(
    IReadOnlyList<CellPosition> ImmediateDestruction,
    IReadOnlyList<DelayedDestruction> DelayedDestructions,
    IReadOnlyList<DestroyerRay> Rays)
{
    public static readonly BonusActivation Empty = new(
        Array.Empty<CellPosition>(),
        Array.Empty<DelayedDestruction>(),
        Array.Empty<DestroyerRay>());
}

public record DelayedDestruction(int DelayMs, CellPosition Origin, IReadOnlyList<CellPosition> Positions);

public record DestroyerRay(CellPosition Origin, MatchOrientation Orientation, IReadOnlyList<CellPosition> Path);

