using System.Windows.Threading;
using Ugiw.Game;
using Ugiw.Domain;

namespace Ugiw.Presentation;

public sealed class MainPresenter
{
    private readonly IMainView _view;
    private readonly GameLoop _coordinator;
    private readonly DispatcherTimer _timer;

    private int _score;
    private TimeSpan _timeLeft;
    private CellPosition? _selected;
    private bool _isBusy;
    private int GAME_TIME_LENGTH => 60;
    private (int x , int y) GAME_GRID_SIZE => (8, 8);

    public MainPresenter(IMainView view, GameLoop coordinator)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));

        _view.PlayRequested += OnPlayRequested;
        _view.GameOverOkRequested += OnGameOverOkRequested;
        _view.CellClicked += OnCellClicked;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => OnTimerTick();
    }

    public void Initialize()
    {
        _timer.Stop();
        _score = 0;
        _timeLeft = TimeSpan.FromSeconds(GAME_TIME_LENGTH);
        _selected = null;
        _isBusy = false;

        _view.ShowMainMenu();
    }

    private void OnPlayRequested(object? sender, EventArgs e)
    {
        _score = 0;
        _timeLeft = TimeSpan.FromSeconds(GAME_TIME_LENGTH);
        _selected = null;
        _isBusy = false;

        _coordinator.InitializeNewGame(rows: GAME_GRID_SIZE.y, columns: GAME_GRID_SIZE.x, paletteSize: 5);

        _view.ShowGame();
        _view.SetScore(_score);
        _view.SetTimeLeft(_timeLeft);
        _view.SetSelection(null);
        _view.RenderBoard(_coordinator.Board!);

        _timer.Start();
    }

    private void OnGameOverOkRequested(object? sender, EventArgs e)
    {
        Initialize();
    }

    private async void OnCellClicked(object? sender, CellPositionEventArgs e)
    {
        if (_isBusy) return;
        if (_coordinator.Board is null) return;

        if (_selected is null)
        {
            _selected = e.Position;
            _view.SetSelection(_selected);
            return;
        }

        var second = e.Position;
        var first = _selected.Value;
        _selected = null;
        _view.SetSelection(null);

        if (!Board.AreAdjacent(first, second))
        {
            _selected = e.Position;
            _view.SetSelection(_selected);
            return;
        }

        _isBusy = true;
        var board = _coordinator.Board;

        var beforeSwap = BoardSnapshot.FromBoard(board);
        var outcome = _coordinator.TrySwap(first, second);

        if (!outcome.Accepted)
        {
            await _view.AnimateRejectedSwapAsync(first, second, board);
            _view.RenderBoard(board);
            _isBusy = false;
            return;
        }

        _score += outcome.ScoreDelta;
        _view.SetScore(_score);

        if (outcome.Rays.Count > 0 || outcome.DelayedDestructions.Count > 0)
            await _view.PlayBonusEffectsAsync(outcome.Rays, outcome.DelayedDestructions);

        if (outcome.Timeline.Count > 0)
        {
            var afterSwap = outcome.Timeline[0];
            await _view.AnimateSwapAsync(beforeSwap, afterSwap);


            var prev = afterSwap;
            for (var i = 1; i + 2 < outcome.Timeline.Count; i += 3)
            {
                var afterDestroy = outcome.Timeline[i];
                var afterGravity = outcome.Timeline[i + 1];
                var afterRefill = outcome.Timeline[i + 2];

                
                await _view.AnimateDestroyAsync(prev, afterDestroy);
                _view.RefreshBonusesBySnapshot(afterDestroy);
                await _view.AnimateFallAsync(afterDestroy, afterGravity);
                await _view.AnimateSpawnAsync(afterGravity, afterRefill);
                prev = afterRefill;
            }
        }

        _view.RenderBoard(board);
        _isBusy = false;
    }

    private void OnTimerTick()
    {
        _timeLeft -= TimeSpan.FromSeconds(1);
        if (_timeLeft <= TimeSpan.Zero)
        {
            _timeLeft = TimeSpan.Zero;
            _timer.Stop();
            _view.SetTimeLeft(_timeLeft);
            _view.ShowGameOver();
            return;
        }

        _view.SetTimeLeft(_timeLeft);
    }
}

