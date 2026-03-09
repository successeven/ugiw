using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Ugiw.Domain;
using Ugiw.Domain.Bonuses;

namespace Ugiw.Presentation;

public sealed class AnimatedBoardView
{
    public const int Rows = 8;
    public const int Columns = 8;
    public const double BoardSize = 512;
    public const double CellSize = BoardSize / Columns;

    private readonly Canvas _canvas;

    private readonly Dictionary<GemId, Border> _elementsById = new();
    private readonly Dictionary<GemId, GemSnapshot> _snapshotsById = new();
    private CellPosition? _selected;
    private GemId? _selectedGemId;
    private const int DURATION_SWIPE_ANIMATE_MS = 450;

    public AnimatedBoardView(Canvas canvas)
    {
        _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        _canvas.Width = BoardSize;
        _canvas.Height = BoardSize;
        _canvas.Background = Brushes.Transparent;
        DrawGrid();
    }

    public void SetSelection(CellPosition? position, Board board)
    {
        _selected = position;

        if (_selectedGemId is not null && _elementsById.TryGetValue(_selectedGemId.Value, out var prev))
            StopSelectionAnimation(prev);

        _selectedGemId = null;

        if (position is null) return;

        var gem = board.GetCell(position.Value).Gem;
        if (gem is null) return;

        _selectedGemId = gem.Id;
        if (_elementsById.TryGetValue(gem.Id, out var el))
            StartSelectionAnimation(el);
    }

    public void RefreshBonusesBySnapshot(BoardSnapshot snapshot)
    {
        foreach (var gemSnapshot in snapshot.Gems)
        {
            if (gemSnapshot.Value.Bonus == null)
                continue;

            if (!_elementsById.TryGetValue(gemSnapshot.Key, out var el)) 
                continue;
            if (!_snapshotsById.TryGetValue(gemSnapshot.Key, out var  currentSnap)) 
                continue;
            
            if (currentSnap.Bonus != null)
                return;
            
            if (el.Child is Viewbox { Child: Shape } vb)
            {
                var newShape =  gemSnapshot.Value.Bonus.Value.Shape;
                
                var fill = new SolidColorBrush(ToMediaColor(currentSnap.Color));
                fill.Freeze();
                newShape.Fill = fill;
                vb.Child = newShape;
            }

            _snapshotsById[gemSnapshot.Key] = gemSnapshot.Value;
        }
    }

    public void SyncRender(Board board)
    {
        if (board is null)
            throw new ArgumentNullException(nameof(board));

        var alive = new HashSet<GemId>();
        for (var r = 0; r < board.Rows; r++)
            for (var c = 0; c < board.Columns; c++)
            {
                var gem = board[r, c].Gem;
                if (gem is null) continue;
                alive.Add(gem.Id);
            }

        foreach (var id in _elementsById.Keys.ToArray())
        {
            if (alive.Contains(id))
                continue;
            _canvas.Children.Remove(_elementsById[id]);
            _elementsById.Remove(id);
        }

        // Создаём/перерисовываем/перемещаем оставшиеся
        for (var r = 0; r < board.Rows; r++)
            for (var c = 0; c < board.Columns; c++)
            {
                var gem = board[r, c].Gem;
                if (gem is null)
                    continue;
                var snapshot = GemSnapshot.FromGem(gem);

                if (!_elementsById.TryGetValue(gem.Id, out var el))
                {
                    el = CreateGemElement(snapshot);
                    _elementsById[gem.Id] = el;
                    _snapshotsById[gem.Id] = snapshot;
                    _canvas.Children.Add(el);
                }
                else
                {
                    if (_snapshotsById.TryGetValue(gem.Id, out var oldSnap) && !oldSnap.Equals(snapshot))
                    {
                        if (ReferenceEquals(el, _elementsById[gem.Id]))
                        {
                            _canvas.Children.Remove(el);
                        }

                        var newEl = CreateGemElement(snapshot);
                        _elementsById[gem.Id] = newEl;
                        _snapshotsById[gem.Id] = snapshot;
                        _canvas.Children.Add(newEl);
                        el = newEl;

                        // Если этот гем выделен — восстановим анимацию выделения.
                        if (_selectedGemId is not null && _selectedGemId.Value.Equals(gem.Id))
                            StartSelectionAnimation(el);
                    }
                    else
                    {
                        _snapshotsById[gem.Id] = snapshot;
                    }
                }

                Canvas.SetLeft(el, c * CellSize);
                Canvas.SetTop(el, r * CellSize);
            }
    }

    public void ResetGems()
    {
        if (_selectedGemId is not null && _elementsById.TryGetValue(_selectedGemId.Value, out var prev))
            StopSelectionAnimation(prev);

        _selected = null;
        _selectedGemId = null;

        foreach (var el in _elementsById.Values)
        {
            el.BeginAnimation(UIElement.OpacityProperty, null);
            _canvas.Children.Remove(el);
        }

        _elementsById.Clear();
        _snapshotsById.Clear();
    }

    public async Task AnimateMovePhaseAsync(BoardSnapshot before, BoardSnapshot after, int durationMs)
    {
        var moved = before.GemPositions.Keys.Intersect(after.GemPositions.Keys)
            .Where(id => !before.GemPositions[id].Equals(after.GemPositions[id]))
            .ToArray();

        var moveTasks = new List<Task>(moved.Length);
        foreach (var id in moved)
        {
            if (!_elementsById.TryGetValue(id, out var el)) continue;
            var to = after.GemPositions[id];
            moveTasks.Add(AnimateMoveAsync(el, to, durationMs: durationMs));
        }

        await Task.WhenAll(moveTasks);
    }

    public async Task AnimateDestroyPhaseAsync(BoardSnapshot before, BoardSnapshot after, int durationMs)
    {
        var destroyed = before.GemPositions.Keys.Except(after.GemPositions.Keys).ToArray();

        var fadeTasks = new List<Task>(destroyed.Length);
        foreach (var id in destroyed)
        {
            if (!_elementsById.TryGetValue(id, out var el)) continue;
            fadeTasks.Add(FadeOutAndRemoveAsync(id, el, durationMs: durationMs));
        }

        await Task.WhenAll(fadeTasks);
    }

    public async Task AnimateSpawnPhaseAsync(BoardSnapshot before, BoardSnapshot after, int durationMs)
    {
        var spawned = after.GemPositions.Keys.Except(before.GemPositions.Keys).ToArray();

        var spawnTasks = new List<Task>(spawned.Length);
        foreach (var id in spawned)
        {
            var pos = after.GemPositions[id];
            var gem = after.Gems[id];

            var el = CreateGemElement(gem);
            _elementsById[id] = el;
            _snapshotsById[id] = gem;
            _canvas.Children.Add(el);

            Canvas.SetLeft(el, pos.Column * CellSize);
            Canvas.SetTop(el, -CellSize);
            spawnTasks.Add(AnimateMoveAsync(el, pos, durationMs: durationMs));
        }

        await Task.WhenAll(spawnTasks);
    }

    public async Task AnimateRejectedSwapAsync(Board board, CellPosition first, CellPosition second)
    {
        // board не меняется; анимация только визуальная: туда-обратно
        var gemA = board.GetCell(first).Gem;
        var gemB = board.GetCell(second).Gem;
        if (gemA is null || gemB is null) 
            return;

        if (!_elementsById.TryGetValue(gemA.Id, out var elA)) 
            return;
        if (!_elementsById.TryGetValue(gemB.Id, out var elB)) 
            return;

        await Task.WhenAll(
            AnimateMoveAsync(elA, second, durationMs: DURATION_SWIPE_ANIMATE_MS),
            AnimateMoveAsync(elB, first, durationMs: DURATION_SWIPE_ANIMATE_MS));

        await Task.WhenAll(
            AnimateMoveAsync(elA, first, durationMs: DURATION_SWIPE_ANIMATE_MS),
            AnimateMoveAsync(elB, second, durationMs: DURATION_SWIPE_ANIMATE_MS));
    }

    public async Task PlayEffectsAsync(IReadOnlyList<DestroyerRay> rays,
        IReadOnlyList<DelayedDestruction> delayedDestructions)
    {
        var tasks = new List<Task>();

        foreach (var ray in rays)
            tasks.Add(PlayDestroyerRayAsync(ray));

        foreach (var d in delayedDestructions)
            tasks.Add(PlayExplosionAsync(d));

        await Task.WhenAll(tasks);
    }

    private async Task PlayDestroyerRayAsync(DestroyerRay ray)
    {
        if (ray.Path.Count == 0) return;

        var marker = new Rectangle
        {
            Width = 10,
            Height = 10,
            RadiusX = 3,
            RadiusY = 3,
            Fill = new SolidColorBrush(Color.FromRgb(0xF5, 0xF6, 0xFA)),
            Opacity = 0.9,
            IsHitTestVisible = false
        };

        var start = CellCenter(ray.Origin);
        Canvas.SetLeft(marker, start.X - marker.Width / 2);
        Canvas.SetTop(marker, start.Y - marker.Height / 2);
        _canvas.Children.Add(marker);

        var sb = new Storyboard();
        var durationMs = Math.Max(80, ray.Path.Count * 22);
        var total = TimeSpan.FromMilliseconds(durationMs);

        var xFrames = new DoubleAnimationUsingKeyFrames();
        var yFrames = new DoubleAnimationUsingKeyFrames();

        Storyboard.SetTarget(xFrames, marker);
        Storyboard.SetTargetProperty(xFrames, new PropertyPath("(Canvas.Left)"));
        Storyboard.SetTarget(yFrames, marker);
        Storyboard.SetTargetProperty(yFrames, new PropertyPath("(Canvas.Top)"));

        // Начальная точка
        xFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame(start.X - marker.Width / 2,
            KeyTime.FromTimeSpan(TimeSpan.Zero)));
        yFrames.KeyFrames.Add(new DiscreteDoubleKeyFrame(start.Y - marker.Height / 2,
            KeyTime.FromTimeSpan(TimeSpan.Zero)));

        for (var i = 0; i < ray.Path.Count; i++)
        {
            var t = (i + 1) / (double)ray.Path.Count;
            var p = CellCenter(ray.Path[i]);
            xFrames.KeyFrames.Add(new LinearDoubleKeyFrame(p.X - marker.Width / 2,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(durationMs * t))));
            yFrames.KeyFrames.Add(new LinearDoubleKeyFrame(p.Y - marker.Height / 2,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(durationMs * t))));
        }

        sb.Children.Add(xFrames);
        sb.Children.Add(yFrames);

        var tcs = new TaskCompletionSource();
        sb.Completed += (_, _) => tcs.TrySetResult();
        sb.Begin();
        await tcs.Task;

        _canvas.Children.Remove(marker);
    }

    private async Task PlayExplosionAsync(DelayedDestruction d)
    {
        await Task.Delay(Math.Max(0, d.DelayMs));

        var center = CellCenter(d.Origin);
        var ellipse = new Ellipse
        {
            Width = CellSize * 0.4,
            Height = CellSize * 0.4,
            Fill = new SolidColorBrush(Color.FromArgb(180, 0xFF, 0xD1, 0x66)),
            Opacity = 0.9,
            IsHitTestVisible = false,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(1, 1),
        };

        Canvas.SetLeft(ellipse, center.X - ellipse.Width / 2);
        Canvas.SetTop(ellipse, center.Y - ellipse.Height / 2);
        _canvas.Children.Add(ellipse);

        var tcs = new TaskCompletionSource();
        var sb = new Storyboard();

        var scale = new DoubleAnimation(1, 9, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        var opacity = new DoubleAnimation(0.9, 0, TimeSpan.FromMilliseconds(180))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };

        Storyboard.SetTarget(scale, ellipse);
        Storyboard.SetTargetProperty(scale, new PropertyPath("RenderTransform.(ScaleTransform.ScaleX)"));
        var scaleY = scale.Clone();
        Storyboard.SetTarget(scaleY, ellipse);
        Storyboard.SetTargetProperty(scaleY, new PropertyPath("RenderTransform.(ScaleTransform.ScaleY)"));

        Storyboard.SetTarget(opacity, ellipse);
        Storyboard.SetTargetProperty(opacity, new PropertyPath("Opacity"));

        sb.Children.Add(scale);
        sb.Children.Add(scaleY);
        sb.Children.Add(opacity);
        sb.Completed += (_, _) => tcs.TrySetResult();
        sb.Begin();

        await tcs.Task;
        _canvas.Children.Remove(ellipse);
    }

    private static Point CellCenter(CellPosition p) =>
        new((p.Column * CellSize) + CellSize / 2, (p.Row * CellSize) + CellSize / 2);

    private void DrawGrid()
    {
        var gridBrush = new SolidColorBrush(Color.FromRgb(0x2A, 0x2D, 0x33));
        gridBrush.Freeze();

        for (var i = 0; i <= Rows; i++)
        {
            var y = i * CellSize;
            _canvas.Children.Add(new Line
            {
                X1 = 0,
                Y1 = y,
                X2 = BoardSize,
                Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = 1
            });
        }

        for (var i = 0; i <= Columns; i++)
        {
            var x = i * CellSize;
            _canvas.Children.Add(new Line
            {
                X1 = x,
                Y1 = 0,
                X2 = x,
                Y2 = BoardSize,
                Stroke = gridBrush,
                StrokeThickness = 1
            });
        }
    }

    private static Border CreateGemElement(GemSnapshot gem)
    {
        var stroke = new SolidColorBrush(Color.FromRgb(0x11, 0x12, 0x15));
        stroke.Freeze();

        var fill = new SolidColorBrush(ToMediaColor(gem.Color));
        fill.Freeze();

        Shape shape = null;
        // Для бонусов — обводка
        if (gem.Bonus is null)
        {
            shape = gem.Color switch
            {
                GemColor.Red => new Ellipse(),
                GemColor.Green => new Rectangle { RadiusX = 10, RadiusY = 10 },
                GemColor.Blue => CreateDiamond(),
                GemColor.Yellow => CreateTriangle(),
                GemColor.Purple => CreateHexagon(),
                _ => new Ellipse(),
            };
        }
        else
        {
            shape = gem.Bonus.Value.Shape ?? new Ellipse();
        }

        shape.Fill = fill;
        shape.Width = CellSize * 0.78;
        shape.Height = CellSize * 0.78;
        shape.Stroke = stroke;
        shape.StrokeThickness = 2;

        var border = new Border
        {
            Width = CellSize,
            Height = CellSize,
            Child = new Viewbox { Child = shape, Stretch = Stretch.Fill },
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = new ScaleTransform(1, 1),
        };


        return border;
    }

    private async Task FadeOutAndRemoveAsync(GemId id, FrameworkElement el, int durationMs)
    {
        await AnimateAsync(
            el,
            UIElement.OpacityProperty,
            new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(durationMs))
        );
        _canvas.Children.Remove(el);
        _elementsById.Remove(id);
    }

    private async Task AnimateMoveAsync(FrameworkElement el, CellPosition to, int durationMs)
    {
        var tcs = new TaskCompletionSource();
        var targetLeft = to.Column * CellSize;
        var targetTop = to.Row * CellSize;

        var sb = new Storyboard();

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        var leftAnim = new DoubleAnimation(Canvas.GetLeft(el), targetLeft, TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = ease
        };
        Storyboard.SetTarget(leftAnim, el);
        Storyboard.SetTargetProperty(leftAnim, new PropertyPath("(Canvas.Left)"));

        var topAnim = new DoubleAnimation(Canvas.GetTop(el), targetTop, TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = ease
        };
        Storyboard.SetTarget(topAnim, el);
        Storyboard.SetTargetProperty(topAnim, new PropertyPath("(Canvas.Top)"));

        sb.Children.Add(leftAnim);
        sb.Children.Add(topAnim);
        sb.Completed += (_, _) => tcs.TrySetResult();
        sb.Begin();

        await tcs.Task;
    }

    private static void StartSelectionAnimation(FrameworkElement el)
    {
        if (el.RenderTransform is not ScaleTransform st)
            return;

        var anim = new DoubleAnimation(1.0, 1.12, TimeSpan.FromMilliseconds(220))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        st.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }

    private static void StopSelectionAnimation(FrameworkElement el)
    {
        if (el.RenderTransform is not ScaleTransform st)
            return;

        st.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        st.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        st.ScaleX = 1;
        st.ScaleY = 1;
    }

    private static Color ToMediaColor(GemColor color) =>
        color switch
        {
            GemColor.Red => Color.FromRgb(0xE7, 0x4C, 0x3C),
            GemColor.Green => Color.FromRgb(0x2E, 0xCC, 0x71),
            GemColor.Blue => Color.FromRgb(0x34, 0x98, 0xDB),
            GemColor.Yellow => Color.FromRgb(0xF1, 0xC4, 0x0F),
            GemColor.Purple => Color.FromRgb(0x9B, 0x59, 0xB6),
            GemColor.Orange => Color.FromRgb(0xE6, 0x7E, 0x22),
            _ => Color.FromRgb(0xBD, 0xC3, 0xC7),
        };

    private static Shape CreateDiamond() =>
        new Path { Data = Geometry.Parse("M 0.5,0 L 1,0.5 L 0.5,1 L 0,0.5 Z"), Stretch = Stretch.Fill };

    private static Shape CreateTriangle() =>
        new Path { Data = Geometry.Parse("M 0.5,0 L 1,1 L 0,1 Z"), Stretch = Stretch.Fill };

    private static Shape CreateHexagon() =>
        new Path
        {
            Data = Geometry.Parse("M 0.25,0 L 0.75,0 L 1,0.5 L 0.75,1 L 0.25,1 L 0,0.5 Z"), Stretch = Stretch.Fill
        };

    public void RemoveDestroyedImmediately(IEnumerable<GemId> destroyed)
    {
        foreach (var id in destroyed)
        {
            if (!_elementsById.TryGetValue(id, out var el)) continue;
            _canvas.Children.Remove(el);
            _elementsById.Remove(id);
        }
    }

    public static Task AnimateAsync(
        DependencyObject target,
        DependencyProperty property,
        AnimationTimeline animation)
    {
        var tcs = new TaskCompletionSource<bool>();

        void OnCompleted(object? s, EventArgs e)
        {
            animation.Completed -= OnCompleted;
            tcs.TrySetResult(true);
        }

        animation.Completed += OnCompleted;

        if (target is UIElement el)
            el.BeginAnimation(property, animation);

        return tcs.Task;
    }
}