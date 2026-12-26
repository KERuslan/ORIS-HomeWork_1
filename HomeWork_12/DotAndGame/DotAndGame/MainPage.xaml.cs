using System.Collections.ObjectModel;
using DotAndGame.Services;
using DotAndGame.Graphics;
using DotAndGame.Shared;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private TcpGameClient? _client;
    private readonly GameFieldDrawable _gameField = new();
    public ObservableCollection<Player> Players { get; } = new();

    public MainPage()
    {
        InitializeComponent();
        Items.ItemsSource = Players;
        GameGraphicsView.Drawable = _gameField;
        Unloaded += (_, _) => _client?.Dispose();
    }

    private async void Connect(object? sender, EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? "";
        if (name.Length == 0)
        {
            ErrorLabel.Text = "Введите имя";
            return;
        }
        if (_client != null) return;

        ConnectButton.IsEnabled = false;
        ErrorLabel.Text = "";
        Players.Clear();
        _gameField.Points.Clear();
        GameGraphicsView.Invalidate();
        var client = new TcpGameClient();
        _client = client;
        client.MessageReceived += message => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_client == client) UpdateGame(message);
        });
        client.Disconnected += () => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_client == client) Disconnect("Соединение с сервером потеряно");
        });

        try
        {
            await client.ConnectAsync("127.0.0.1", 8888, name);
            if (_client != client) return;
            Login.IsVisible = false;
            ContentGrid.IsVisible = true;
        }
        catch (Exception ex)
        {
            Disconnect($"Не удалось подключиться. {ex.Message}");
        }
    }

    private void Disconnect(string error)
    {
        var client = _client;
        _client = null;
        client?.Dispose();
        ContentGrid.IsVisible = false;
        Login.IsVisible = true;
        ConnectButton.IsEnabled = true;
        ErrorLabel.Text = error;
    }

    private void UpdateGame(GameMessage message)
    {
        if (message.Players != null)
        {
            Players.Clear();
            foreach (var player in message.Players) Players.Add(player);
        }

        if (message.Type == "GameState")
        {
            _gameField.Points.Clear();
            if (message.Points != null) _gameField.Points.AddRange(message.Points);
        }
        if (message.Type == "PointAdded")
            _gameField.Points.Add(new GamePoint
            {
                X = message.X, Y = message.Y, PlayerId = message.PlayerId!, Color = message.Color
            });

        GameGraphicsView.Invalidate();
    }

    private async void PlacePoint(object? sender, TouchEventArgs e)
    {
        if (_client == null || e.Touches.Length == 0) return;
        var point = e.Touches[0];
        float x = point.X / (float)GameGraphicsView.Width;
        float y = point.Y / (float)GameGraphicsView.Height;
        try
        {
            await _client.SendPointAsync(x, y);
        }
        catch (Exception ex)
        {
            Disconnect($"Ошибка отправки. {ex.Message}");
        }
    }
}
