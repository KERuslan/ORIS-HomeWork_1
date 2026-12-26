using Catan.Shared;
using System.Security.Authentication;

namespace Catan;

public partial class MainPage : ContentPage
{
    private readonly DiceFace _faces = new();
    private readonly Island _island = new();
    private readonly List<string> _chat = new();
    private GameClient? _client;
    private State _state = new();
    private string _tab = "Turn";
    private string _key = "";
    private string? _token;
    private int _unread;
    private static readonly Color Gold = Color.FromArgb("#952914");
    private static readonly Color Muted = Color.FromArgb("#64452D");
    private static readonly Color Ink = Color.FromArgb("#562918");
    private Player Me => _state.Players[_state.Me];
    private bool Can(string action) => _state.Moves.ContainsKey(action);

    public MainPage()
    {
        InitializeComponent();
        Code.Text = Environment.GetEnvironmentVariable("CATAN_PIN");
        Nick.Text = Environment.GetEnvironmentVariable("CATAN_SEAT");
        Field.Drawable = _island;
        Dice.Drawable = _faces;
        foreach (var b in new[] { Join, TurnButton, PlayersButton, ChatButton }) Press(b);
        Loaded += Load;
        Unloaded += (_, _) => _client?.Dispose();
    }

    private async void Load(object? sender, EventArgs e)
    {
        Loaded -= Load;
        _island.Game = new State
        {
            Terrain = [4,2,0,3,1,2,1,0,4,5,0,3,2,3,1,4,0,3,2],
            Numbers = [5,2,6,4,3,9,3,11,5,0,10,8,4,8,10,9,11,12,6], Robber = 9
        };
        try
        {
            await _island.LoadAsync();
            Field.Invalidate();
        }
        catch (Exception ex) { Error.Text = ex.Message; }
    }

    private void Resize(object? sender, EventArgs e)
    {
        if (Panel == null) return;
        bool narrow = LayoutGrid.Width < 790 && LayoutGrid.Height > 560;
        LayoutGrid.ColumnDefinitions[1].Width = new GridLength(narrow ? 0 : LayoutGrid.Width < 980 ? 310 : 376);
        LayoutGrid.RowDefinitions[1].Height = narrow ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(Panel, narrow ? 0 : 1);
        Grid.SetRow(Panel, narrow ? 1 : 0);
    }

    private async void Connect(object? sender, EventArgs e)
    {
        if (_client != null) return;
        string name = Nick.Text?.Trim() ?? "";
        string code = Code.Text?.Trim().ToUpperInvariant() ?? "";
        string host = Host.Text?.Trim() ?? "";
        if (name.Length == 0 || code.Length != 12 || host.Length == 0)
        {
            Error.Text = "Укажите ник, адрес и код сервера";
            return;
        }
        Join.IsEnabled = false;
        Error.Text = "";
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(code + name.Normalize().ToUpperInvariant()));
        _key = Path.Combine(FileSystem.AppDataDirectory, Convert.ToHexString(hash) + ".seat");
        var client = new GameClient();
        _client = client;
        client.Received += m => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_client == client) Receive(m);
        });
        try
        {
            _token = File.Exists(_key) ? await File.ReadAllTextAsync(_key) : null;
            await client.ConnectAsync(host, code, name, _token);
        }
        catch (Exception ex)
        {
            Close(ex is AuthenticationException ? "Проверьте код сервера" : ex.Message);
        }
        finally { Join.IsEnabled = true; }
    }

    private async Task SaveSeatAsync(string path, string token)
    {
        try { await File.WriteAllTextAsync(path, token); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notice.Text = "Не удалось сохранить вход для переподключения";
        }
    }

    private void Close(string error)
    {
        var client = _client;
        _client = null;
        client?.Dispose();
        this.AbortAnimation("Build");
        this.AbortAnimation("Roll");
        Login.IsVisible = true;
        Seats.IsVisible = Table.IsVisible = Hand.IsVisible = false;
        _island.Mode = "";
        _island.Progress = 1;
        _island.Previous = null;
        _island.Game = null;
        Field.Invalidate();
        Turn.Text = "Игра для четверых";
        SetDice(0, 0);
        Error.Text = error;
        _chat.Clear();
        _unread = 0;
        _tab = "Turn";
        _state = new State();
        Body.Clear();
        Hand.Clear();
    }

    private async void ExitGame(object? sender, EventArgs e)
    {
        if (await DisplayAlert("Выйти из игры?", "Если выйдут все, партия завершится.", "Выйти", "Остаться")) Close("");
    }

    private async Task Send(Message m)
    {
        if (_client == null) return;
        try { await _client.SendAsync(m); }
        catch (Exception ex) { Close(ex.Message); }
    }

    private void Receive(Message m)
    {
        if (m.Type == "Closed") { Close("Связь потеряна. Войдите с тем же ником."); return; }
        if (m.Type == "Error") { Notice.Text = m.Text; return; }
        if (m.Type == "Chat")
        {
            _chat.Add(m.Text!);
            if (_chat.Count > 100) _chat.RemoveAt(0);
            if (_tab == "Chat") Render();
            else ChatButton.Text = $"Чат · {++_unread}";
            return;
        }
        if (m.State == null) return;
        if (m.Token != null && m.Token != _token)
        {
            _token = m.Token;
            _ = SaveSeatAsync(_key, _token);
        }
        var old = _state;
        _state = m.State;
        if (old.Phase == "Lobby" && _state.Phase != "Lobby" || _state.Phase == "Win") _tab = "Turn";
        Login.IsVisible = false;
        Seats.IsVisible = Table.IsVisible = Hand.IsVisible = true;
        Identity.Text = Me.Name + "  ·  " + Me.Points + " / 10";
        Identity.TextColor = Ink;
        Turn.Text = _state.Phase switch
        {
            "Lobby" => $"За столом {_state.Players.Length} / 4",
            "Win" => _state.Info,
            _ => _state.Me == _state.Turn ? "Ваш ход" : "Ходит " + _state.Players[_state.Turn].Name
        };
        _island.Previous = old.Players.Length == 0 ? null : old;
        _island.Game = _state;
        _island.Mode = _state.Phase switch
        {
            "Setup" when Can("House") => "House",
            "FirstRoad" or "Free" when Can("Road") => "Road",
            "Robber" when Can("Move") => "Move",
            _ => ""
        };
        AnimateBoard(old);
        ShowSeats();
        ShowHand();
        Render();

    }

    private void SetDice(int first, int second, bool rolling = false)
    {
        _faces.Set(first, second);
        Dice.Invalidate();
        Total.Text = rolling || first == 0 ? "" : (first + second).ToString();
    }

    private void AnimateBoard(State old)
    {
        this.AbortAnimation("Build");
        _island.Progress = 1;
        if (!old.Houses.SequenceEqual(_state.Houses) || !old.Roads.SequenceEqual(_state.Roads) || old.Robber != _state.Robber)
        {
            new Animation(t =>
            {
                _island.Progress = (float)t;
                Field.Invalidate();
            }).Commit(this, "Build", 16, 270, Easing.CubicOut);
        }
        Field.Invalidate();
        if (old.Roll == _state.Roll) { SetDice(_state.Dice[0], _state.Dice[1]); return; }
        new Animation(t =>
        {
            Dice.Rotation = 18 * Math.Sin(t * Math.PI * 4);
            Dice.Scale = 1 + .25 * Math.Sin(Math.PI * t);
            SetDice(Random.Shared.Next(1, 7), Random.Shared.Next(1, 7), true);
        }).Commit(this, "Roll", 36, 380, Easing.CubicOut, (_, _) =>
        {
            SetDice(_state.Dice[0], _state.Dice[1]);
            Dice.Rotation = 0;
            Dice.Scale = 1;
        });
    }

    private async void Touch(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        int n = _island.Hit(e.Touches[0]);
        if (n >= 0) await Send(new Message(_island.Mode, n));
    }

    private void ShowTurn(object? sender, EventArgs e) { _tab = "Turn"; Render(); }
    private void ShowPlayers(object? sender, EventArgs e) { _tab = "Players"; Render(); }
    private void ShowChat(object? sender, EventArgs e) { _tab = "Chat"; Render(); }

    private async void SendChat(object? sender, EventArgs e)
    {
        string text = ChatEntry.Text?.Trim() ?? "";
        if (text.Length == 0) return;
        ChatEntry.Text = "";
        await Send(new Message("Chat", Text: text));
    }
}
