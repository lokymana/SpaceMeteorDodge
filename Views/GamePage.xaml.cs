using System.Text.Json;
using SpaceMeteorDodge.Model;
using SpaceMeteorDodge.Models;
using Microsoft.Maui.Layouts;
using Plugin.Maui.Audio;

namespace SpaceMeteorDodge.Views;

public partial class GamePage : ContentPage
{
    private const int RoundSeconds = 30;
    private const int MaxFruitsOnScreen = 15;
    private const int FruitSize = 44;
    private const string ScoreHistoryKey = "ScoreHistory";

    private readonly IAudioManager audioManager = AudioManager.Current;
    private readonly Dictionary<string, IAudioPlayer> soundPlayers = new();
    private readonly Random random = new();
    private readonly List<Image> fallingFruits = new();

    private bool hasShownFruitInfo;
    private bool gameOver;
    private bool isGameLoopRunning;
    private bool isCountdownRunning;
    private int remainingTime = RoundSeconds;
    private int score;

    public GamePage()
    {
        InitializeComponent();
        PopulateFruitInfoList();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        RestartButton.IsVisible = false;
        ScoreBoardPanel.IsVisible = false;
        TimerFrame.IsVisible = false;
        Basket.IsVisible = false;
        Basket.InputTransparent = true;
        Basket.IsEnabled = false;

        if (!hasShownFruitInfo)
        {
            hasShownFruitInfo = true;
            FruitInfoPanel.IsVisible = true;
        }
    }

    private void PopulateFruitInfoList()
    {
        FruitInfoList.Children.Clear();

        foreach (var fruit in FruitFactory.GetFruits())
        {
            FruitInfoList.Children.Add(new HorizontalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    new Image { Source = fruit.Image, WidthRequest = 28, HeightRequest = 28 },
                    new Label { Text = $"{fruit.Name}: {fruit.Point} puan", VerticalTextAlignment = TextAlignment.Center, TextColor = Colors.White }
                }
            });
        }
    }

    private async Task PlaySoundAsync(string filename)
    {
        try
        {
            if (!soundPlayers.TryGetValue(filename, out var player))
            {
                var file = await FileSystem.OpenAppPackageFileAsync(filename);
                player = audioManager.CreatePlayer(file);
                soundPlayers[filename] = player;
            }

            if (player.IsPlaying)
            {
                player.Stop();
            }

            player.Play();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SOUND] {filename} calinamadi: {ex.Message}");
        }
    }

    private void OnStartAfterInfoClicked(object sender, EventArgs e)
    {
        FruitInfoPanel.IsVisible = false;
        Basket.IsVisible = true;
        Basket.InputTransparent = false;
        Basket.IsEnabled = true;
        StartNewRound();
    }

    private void StartNewRound()
    {
        ResetGameState();
        TimerFrame.IsVisible = true;
        StartGameLoop();
        StartCountdownTimer();
    }

    private void ResetGameState()
    {
        gameOver = false;
        isGameLoopRunning = false;
        isCountdownRunning = false;
        remainingTime = RoundSeconds;
        score = 0;

        ScoreLabel.Text = "Skor: 0";
        TimerLabel.Text = RoundSeconds.ToString();
        TimerLabel.TextColor = Colors.Black;
        RestartButton.IsVisible = false;
        ScoreBoardPanel.IsVisible = false;

        foreach (var fruit in fallingFruits.ToList())
        {
            GameCanvas.Children.Remove(fruit);
        }

        fallingFruits.Clear();
        AbsoluteLayout.SetLayoutBounds(Basket, new Rect(150, 440, 90, 46));
    }

    private void OnPanUpdated(object sender, PanUpdatedEventArgs e)
    {
        if (gameOver || e.StatusType != GestureStatus.Running)
        {
            return;
        }

        var bounds = AbsoluteLayout.GetLayoutBounds(Basket);
        var newX = bounds.X + e.TotalX;
        newX = Math.Max(0, Math.Min(GameCanvas.Width - bounds.Width, newX));
        AbsoluteLayout.SetLayoutBounds(Basket, new Rect(newX, bounds.Y, bounds.Width, bounds.Height));
    }

    private void StartGameLoop()
    {
        if (isGameLoopRunning)
        {
            return;
        }

        isGameLoopRunning = true;
        Dispatcher.StartTimer(TimeSpan.FromMilliseconds(50), () =>
        {
            if (gameOver)
            {
                isGameLoopRunning = false;
                return false;
            }

            DropFruit();
            _ = MoveFruitsAsync();
            return true;
        });
    }

    private void DropFruit()
    {
        if (!isGameLoopRunning)
        {
            return;
        }

        if (fallingFruits.Count >= MaxFruitsOnScreen || random.NextDouble() > 0.76)
        {
            return;
        }

        var fruitType = FruitFactory.GetRandomFruit();
        var fruit = new Image
        {
            Source = fruitType.Image,
            WidthRequest = FruitSize,
            HeightRequest = FruitSize,
            BindingContext = fruitType
        };

        var x = random.Next(0, (int)Math.Max(1, GameCanvas.Width - FruitSize));
        AbsoluteLayout.SetLayoutBounds(fruit, new Rect(x, 0, FruitSize, FruitSize));
        AbsoluteLayout.SetLayoutFlags(fruit, AbsoluteLayoutFlags.None);

        GameCanvas.Children.Add(fruit);
        fallingFruits.Add(fruit);
    }

    private async Task MoveFruitsAsync()
    {
        if (!isGameLoopRunning)
        {
            return;
        }

        var basketBounds = AbsoluteLayout.GetLayoutBounds(Basket);

        for (var i = fallingFruits.Count - 1; i >= 0; i--)
        {
            var fruit = fallingFruits[i];
            var fruitType = fruit.BindingContext as FruitType;
            if (fruitType is null)
            {
                continue;
            }

            var bounds = AbsoluteLayout.GetLayoutBounds(fruit);
            bounds.Y += fruitType.Speed;
            AbsoluteLayout.SetLayoutBounds(fruit, bounds);

            var intersects = bounds.Y + bounds.Height >= basketBounds.Y &&
                             bounds.X + bounds.Width > basketBounds.X &&
                             bounds.X < basketBounds.X + basketBounds.Width;

            if (intersects)
            {
                GameCanvas.Children.Remove(fruit);
                fallingFruits.RemoveAt(i);
                await ApplyFruitEffectAsync(fruitType);
            }
            else if (bounds.Y > GameCanvas.Height)
            {
                GameCanvas.Children.Remove(fruit);
                fallingFruits.RemoveAt(i);
            }
        }
    }

    private async Task ApplyFruitEffectAsync(FruitType fruitType)
    {
        score += fruitType.Point;
        ScoreLabel.Text = $"Skor: {score}";

        if (fruitType.IsRotten)
        {
            await PlaySoundAsync("rotten.mp3");
            return;
        }

        await PlaySoundAsync(fruitType.IsGolden ? "golden.mp3" : "good.mp3");
    }

    private void StartCountdownTimer()
    {
        if (isCountdownRunning)
        {
            return;
        }

        remainingTime = RoundSeconds;
        TimerLabel.Text = remainingTime.ToString();
        TimerLabel.TextColor = Colors.Black;
        isCountdownRunning = true;

        Dispatcher.StartTimer(TimeSpan.FromSeconds(1), () =>
        {
            if (gameOver)
            {
                isCountdownRunning = false;
                return false;
            }

            remainingTime--;
            TimerLabel.Text = remainingTime.ToString();

            if (remainingTime <= 5)
            {
                TimerLabel.TextColor = Colors.Red;
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    await TimerLabel.ScaleToAsync(1.35, 100);
                    await TimerLabel.ScaleToAsync(1.0, 100);
                });
            }

            if (remainingTime > 0)
            {
                return true;
            }

            GameOver();
            return false;
        });
    }

    private void GameOver()
    {
        if (gameOver)
        {
            return;
        }

        gameOver = true;
        isGameLoopRunning = false;
        isCountdownRunning = false;

        SaveScore(score);
        ShowScoreBoard(score);
        RestartButton.IsVisible = true;
    }

    private void SaveScore(int finalScore)
    {
        try
        {
            var historyJson = Preferences.Get(ScoreHistoryKey, "");
            var history = string.IsNullOrEmpty(historyJson)
                ? new ScoreHistory()
                : JsonSerializer.Deserialize<ScoreHistory>(historyJson) ?? new ScoreHistory();

            history.Scores.Add(finalScore);
            history.Scores = history.Scores.OrderByDescending(x => x).Take(5).ToList();

            Preferences.Set(ScoreHistoryKey, JsonSerializer.Serialize(history));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[HATA] Skor kaydedilemedi: {ex.Message}");
        }
    }

    private void ShowScoreBoard(int finalScore)
    {
        ScoreList.Children.Clear();

        var scores = Preferences.Default.Get(ScoreHistoryKey, string.Empty);
        var history = string.IsNullOrEmpty(scores)
            ? new ScoreHistory()
            : JsonSerializer.Deserialize<ScoreHistory>(scores) ?? new ScoreHistory();

        if (history.Scores.Count == 0)
        {
            ScoreBoardPanel.IsVisible = true;
            return;
        }

        var rank = 1;
        foreach (var savedScore in history.Scores)
        {
            ScoreList.Children.Add(new Label
            {
                Text = $"{rank}. Skor: {savedScore}",
                FontSize = 18,
                HorizontalOptions = LayoutOptions.Center,
                TextColor = savedScore == finalScore ? Colors.Gold : Colors.White,
                FontAttributes = savedScore == finalScore ? FontAttributes.Bold : FontAttributes.None
            });

            rank++;
        }

        ScoreBoardPanel.IsVisible = true;
    }

    private void OnCloseScoreBoardClicked(object sender, EventArgs e)
    {
        ScoreBoardPanel.IsVisible = false;
        RestartButton.IsVisible = true;
    }

    private void OnRestartClicked(object sender, EventArgs e)
    {
        if (ScoreBoardPanel.IsVisible)
        {
            return;
        }

        StartNewRound();
    }
}
