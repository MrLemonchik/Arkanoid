using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Arkanoid.Wpf;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer timer = new()
    {
        Interval = TimeSpan.FromMilliseconds(Game.TickMilliseconds)
    };

    private readonly HashSet<Key> movementKeys = new();
    // При запуске из ZIP папка EXE меняется, а папка профиля остаётся общей.
    private readonly SaveManager saveManager = new(
        Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA")
            ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Arkanoid", "savegame.json"),
        legacySavePath: Path.Combine(AppContext.BaseDirectory, "savegame.json"));
    private Game? game;

    public MainWindow()
    {
        InitializeComponent();
        timer.Tick += OnTick;
        Board.Present(new Game().State);
        ShowMenu("Главное меню", "Отбивайте мяч платформой и разбейте все блоки.");
    }

    private void NewGame(object sender, RoutedEventArgs e) => StartGame(new Game());

    private void LoadGame(object sender, RoutedEventArgs e)
    {
        GameState? state = saveManager.Load();
        if (state is null || state.Status != GameStatus.Running ||
            state.FieldWidth < 3 || state.FieldHeight < 3 ||
            !state.Balls.Any(ball => ball is { IsActive: true }) ||
            !state.Bricks.Any(brick => brick is { IsDestroyed: false }) ||
            state.Balls.Any(ball => ball is null) || state.Bricks.Any(brick => brick is null) ||
            state.Bonuses.Any(bonus => bonus is null))
        {
            ShowMenu("Загрузка игры", "Сохранение недоступно или повреждено. Можно начать новую игру.");
            return;
        }

        StartGame(new Game(state));
    }

    private void StartGame(Game nextGame)
    {
        game = nextGame;
        StatsPanel.Visibility = Visibility.Visible;
        GameActions.Visibility = Visibility.Visible;
        RefreshBoard(nextGame.State);
        Resume();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (game is null)
            return;

        bool moveLeft = movementKeys.Contains(Key.Left) || movementKeys.Contains(Key.A);
        bool moveRight = movementKeys.Contains(Key.Right) || movementKeys.Contains(Key.D);
        game.Step(moveLeft, moveRight);
        RefreshBoard(game.State);

        if (game.State.Status == GameStatus.Running)
            return;

        timer.Stop();
        movementKeys.Clear();
        GameActions.Visibility = Visibility.Collapsed;
        if (game.State.Status == GameStatus.Won)
            ShowMenu("Победа", $"Все блоки разбиты. Итоговый счёт — {game.State.Score}.");
        else
            ShowMenu("Игра окончена", $"Все мячи потеряны. Итоговый счёт — {game.State.Score}.");
    }

    private void RefreshBoard(GameState state)
    {
        Board.Present(state);
        ScoreText.Text = state.Score.ToString();
        BrickText.Text = state.Bricks.Count.ToString();
        BallText.Text = state.Balls.Count(ball => ball.IsActive).ToString();
    }

    private void ShowMenu(string title, string description)
    {
        OverlayTitle.Text = title;
        OverlayText.Text = description;
        Overlay.Visibility = Visibility.Visible;
        NewGameButton.Visibility = Visibility.Visible;
        ContinueButton.Visibility = Visibility.Visible;
        ContinueButton.IsEnabled = saveManager.HasSave();
        ResumeButton.Visibility = Visibility.Collapsed;
        NewGameButton.Focus();
    }

    private void TogglePause(object sender, RoutedEventArgs e)
    {
        if (game?.State.Status != GameStatus.Running)
            return;

        if (timer.IsEnabled)
            Pause();
        else
            Resume();
    }

    private void Pause()
    {
        timer.Stop();
        movementKeys.Clear();
        OverlayTitle.Text = "Пауза";
        OverlayText.Text = "Нажмите Esc или кнопку, чтобы вернуться к игре.";
        Overlay.Visibility = Visibility.Visible;
        NewGameButton.Visibility = Visibility.Collapsed;
        ContinueButton.Visibility = Visibility.Collapsed;
        ResumeButton.Visibility = Visibility.Visible;
        PauseButton.Content = "Продолжить";
        ResumeButton.Focus();
    }

    private void Resume()
    {
        movementKeys.Clear();
        Overlay.Visibility = Visibility.Collapsed;
        PauseButton.Content = "Пауза";
        PauseButton.Focus();
        timer.Start();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (game?.State.Status != GameStatus.Running)
            return;

        switch (e.Key)
        {
            case Key.Left or Key.A or Key.Right or Key.D when timer.IsEnabled:
                movementKeys.Add(e.Key);
                break;
            case Key.Escape when !e.IsRepeat:
                TogglePause(sender, e);
                break;
            case Key.Q when !e.IsRepeat:
                Close();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (movementKeys.Remove(e.Key))
            e.Handled = true;
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (timer.IsEnabled)
            Pause();
    }

    private void ExitGame(object sender, RoutedEventArgs e) => Close();

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        timer.Stop();
        if (game?.State.Status == GameStatus.Running && !saveManager.TrySave(game.State, out string? error))
        {
            e.Cancel = true;
            Pause();
            MessageBox.Show(this, error, "Не удалось сохранить игру", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
