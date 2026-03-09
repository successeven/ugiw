using System.Windows;
using Ugiw.Presentation;
using Ugiw.Domain;
using Ugiw.Domain.Bonuses;

namespace Ugiw;

public partial class MainWindow : Window, IMainView
{
    public event EventHandler? PlayRequested;
    public event EventHandler? GameOverOkRequested;
    public event EventHandler<CellPositionEventArgs>? CellClicked;

    private CellPosition? _selected;
    private readonly AnimatedBoardView _boardView;
    private Board? _lastBoard;
    
    private const int DURATION_FADE_OUT_ANIMATE_MS = 300;
    private const int DURATION_MOVE_ANIMATE_MS = 200;

    public MainWindow()
    {
        InitializeComponent();

        _boardView = new AnimatedBoardView(BoardCanvas);

        PlayButton.Click += (_, _) => PlayRequested?.Invoke(this, EventArgs.Empty);
        GameOverOkButton.Click += (_, _) => GameOverOkRequested?.Invoke(this, EventArgs.Empty);

        BoardCanvas.MouseLeftButtonDown += (_, e) =>
        {
            var pos = TryHitTestCell(e.GetPosition(BoardCanvas));
            if (pos is null) return;
            CellClicked?.Invoke(this, new CellPositionEventArgs(pos.Value));
        };
    }

    public void ShowMainMenu()
    {
        MainMenuPanel.Visibility = Visibility.Visible;
        GamePanel.Visibility = Visibility.Collapsed;
        GameOverPanel.Visibility = Visibility.Collapsed;
    }

    public void ShowGame()
    {
        MainMenuPanel.Visibility = Visibility.Collapsed;
        GamePanel.Visibility = Visibility.Visible;
        GameOverPanel.Visibility = Visibility.Collapsed;

        // Новый запуск игры должен начинаться с чистого визуального состояния.
        _boardView.ResetGems();
        _lastBoard = null;
    }

    public void ShowGameOver()
    {
        GameOverPanel.Visibility = Visibility.Visible;
    }

    public void SetScore(int score) => ScoreText.Text = score.ToString();

    public void SetTimeLeft(TimeSpan timeLeft) => TimeText.Text = $"{Math.Max(0, (int)Math.Ceiling(timeLeft.TotalSeconds))} с";

    public void SetSelection(CellPosition? position)
    {
        _selected = position;
        if (_lastBoard is not null)
            _boardView.SetSelection(_selected, _lastBoard);
    }

    public void RenderBoard(Board board)
    {
        _lastBoard = board ?? throw new ArgumentNullException(nameof(board));
        _boardView.SyncRender(board);
        _boardView.SetSelection(_selected, board);
    }

    public void RefreshBonusesBySnapshot(BoardSnapshot snapshot)
    {
        _boardView.RefreshBonusesBySnapshot(snapshot);
        
    }

    public Task AnimateSwapAsync(BoardSnapshot before, BoardSnapshot afterSwap) =>
        _boardView.AnimateMovePhaseAsync(before, afterSwap, durationMs: DURATION_MOVE_ANIMATE_MS);

    public Task AnimateDestroyAsync(BoardSnapshot before, BoardSnapshot afterDestroy) =>
        _boardView.AnimateDestroyPhaseAsync(before, afterDestroy, durationMs: DURATION_MOVE_ANIMATE_MS);

    public Task AnimateFallAsync(BoardSnapshot before, BoardSnapshot afterGravity) =>
        _boardView.AnimateMovePhaseAsync(before, afterGravity, durationMs: DURATION_MOVE_ANIMATE_MS);

    public Task AnimateSpawnAsync(BoardSnapshot before, BoardSnapshot afterRefill) =>
        _boardView.AnimateSpawnPhaseAsync(before, afterRefill, durationMs: DURATION_MOVE_ANIMATE_MS);

    public Task AnimateRejectedSwapAsync(CellPosition first, CellPosition second, Board board)
    {
        _lastBoard = board;
        return _boardView.AnimateRejectedSwapAsync(board, first, second);
    }

    public Task PlayBonusEffectsAsync(IReadOnlyList<DestroyerRay> rays, IReadOnlyList<DelayedDestruction> delayedDestructions)
    {
        return _boardView.PlayEffectsAsync(rays, delayedDestructions);
    }

    private CellPosition? TryHitTestCell(Point p)
    {
        const double size = 512.0;
        const int rows = 8;
        const int cols = 8;

        if (p.X < 0 || p.Y < 0 || p.X >= size || p.Y >= size) return null;

        var cellSize = size / cols;
        var col = (int)(p.X / cellSize);
        var row = (int)(p.Y / cellSize);
        if (row < 0 || row >= rows || col < 0 || col >= cols) return null;

        return new CellPosition(row, col);
    }
}