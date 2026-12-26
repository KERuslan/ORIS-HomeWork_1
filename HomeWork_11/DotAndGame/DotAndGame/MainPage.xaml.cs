using System.Collections.ObjectModel;
using DotAndGame.Services;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private TcpChatClient? _client;
    public ObservableCollection<string> Messages { get; } = new();

    public MainPage()
    {
        InitializeComponent();
        Items.ItemsSource = Messages;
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
        Messages.Clear();
        var client = new TcpChatClient();
        _client = client;
        client.MessageReceived += message => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_client == client) Messages.Add(message);
        });
        client.Disconnected += () => MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_client == client) Disconnect("Соединение с сервером потеряно");
        });

        try
        {
            await client.ConnectAsync("127.0.0.1", 8888, name);
            if (_client != client) return;
            UserNameLabel.Text = $"Пользователь: {name}";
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

    private async void Send(object? sender, EventArgs e)
    {
        string message = MessageEntry.Text?.Trim() ?? "";
        if (_client == null || message.Length == 0) return;
        MessageEntry.Text = "";
        try
        {
            await _client.SendMessageAsync(message);
        }
        catch (Exception ex)
        {
            Disconnect($"Ошибка отправки. {ex.Message}");
        }
    }
}

