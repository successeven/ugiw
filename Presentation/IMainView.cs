using Ugiw.Domain;

namespace Ugiw.Presentation;

public interface IMainView
{
    event EventHandler? PlayRequested;
    event EventHandler? GameOverOkRequested;
    event EventHandler<CellPositionEventArgs>? CellClicked;

    void ShowMainMenu();
    void ShowGame();
    void ShowGameOver();

    void SetScore(int score);
    void SetTimeLeft(TimeSpan timeLeft);

    void SetSelection(CellPosition? position);
    void RenderBoard(Board board);

    void RefreshBonusesBySnapshot( BoardSnapshot snapshot);

    Task AnimateSwapAsync(BoardSnapshot before, BoardSnapshot afterSwap);
    Task AnimateDestroyAsync(BoardSnapshot before, BoardSnapshot afterDestroy);
    Task AnimateFallAsync(BoardSnapshot before, BoardSnapshot afterGravity);
    Task AnimateSpawnAsync(BoardSnapshot before, BoardSnapshot afterRefill);

    Task AnimateRejectedSwapAsync(CellPosition first, CellPosition second, Board board);
    Task PlayBonusEffectsAsync(IReadOnlyList<Ugiw.Domain.Bonuses.DestroyerRay> rays, IReadOnlyList<Ugiw.Domain.Bonuses.DelayedDestruction> delayedDestructions);
}

public sealed class CellPositionEventArgs : EventArgs
{
    public CellPosition Position { get; }

    public CellPositionEventArgs(CellPosition position) => Position = position;
}

