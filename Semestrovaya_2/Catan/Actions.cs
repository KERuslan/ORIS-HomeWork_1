using Catan.Shared;

namespace Catan;

public partial class MainPage
{
    private static Label Caption(string text, Color? color = null, int size = 15) => new()
    {
        FontFamily = size >= 17 ? "Georgia" : "Segoe UI", Text = text, TextColor = color ?? Ink, FontSize = size,
        FontAttributes = size >= 17 ? FontAttributes.Bold : FontAttributes.None,
        VerticalOptions = LayoutOptions.Center
    };

    private static Button ActionButton(string text, Action action, bool primary = false)
    {
        var button = new Button { Text = text };
        if (primary)
        {
            button.BackgroundColor = Color.FromArgb("#982D18");
            button.TextColor = Colors.White;
            button.FontAttributes = FontAttributes.Bold;
        }
        Press(button);
        button.Clicked += (_, _) => action();
        return button;
    }

    private void Add(string text, Color? color = null, int size = 15) => Body.Add(Caption(text, color, size));

    private void Command(string title, string type, int id = 0, bool primary = false) =>
        Body.Add(ActionButton(title, () => _ = Send(new Message(type, id)), primary));

    private static Image Art(int index, int height) => new()
    {
        Source = ImageSource.FromStream(async token => await FileSystem.OpenAppPackageFileAsync($"card{index}.jpg")),
        HeightRequest = height, WidthRequest = height * .67, Aspect = Aspect.AspectFit
    };

    private static void Press(Button b)
    {
        b.Pressed += (_, _) => _ = b.ScaleTo(.97, 80, Easing.CubicOut);
        b.Released += (_, _) => _ = b.ScaleTo(1, 150, Easing.CubicOut);
    }

    private void Purchase(Button button, string cost)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitionCollection
        {
            new ColumnDefinition(112), new ColumnDefinition(GridLength.Star)
        }, ColumnSpacing = 12 };
        row.Add(button, 0);
        row.Add(Caption(cost, Muted, 14), 1);
        Body.Add(row);
    }

    private void ShowSeats()
    {
        Seats.Clear();
        for (int i = 0; i < _state.Players.Length; i++)
        {
            var p = _state.Players[i];
            bool current = i == _state.Turn && _state.Phase != "Lobby";
            var row = new Grid
            {
                Padding = new Thickness(10, 8), ColumnSpacing = 8,
                BackgroundColor = Color.FromArgb(current ? "#824626" : "#4E2D1F"),
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(10), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)
                }
            };
            row.Add(new BoxView { Color = Island.ColorsBySeat[i], HeightRequest = 10, CornerRadius = 5,
                VerticalOptions = LayoutOptions.Center }, 0);
            var name = Caption(p.Name, Colors.White, 14);
            name.LineBreakMode = LineBreakMode.TailTruncation;
            row.Add(name, 1);
            row.Add(Caption(p.Online ? p.Points.ToString() : "×", Island.ColorsBySeat[i], 18), 2);
            Seats.Add(row, i);
        }
    }

    private void ShowHand()
    {
        Hand.Clear();
        for (int i = 0; i < 5; i++)
        {
            var group = new HorizontalStackLayout { Spacing = 9, HorizontalOptions = LayoutOptions.Center };
            group.Add(Art(i, 50));
            var text = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center };
            text.Add(Caption(Me.Hand[i].ToString(), Color.FromArgb("#FFDC8C"), 21));
            text.Add(Caption(Protocol.Resources[i], Colors.White, 13));
            group.Add(text);
            Hand.Add(group, i);
        }
    }

    private void Players()
    {
        Add("За столом", Gold, 20);
        for (int i = 0; i < _state.Players.Length; i++)
        {
            var p = _state.Players[i];
            string status = !p.Online ? " · нет связи" : _state.Phase != "Lobby" && i == _state.Turn ? " · ходит" : "";
            Add($"{p.Name}   {p.Points} очк.{status}", Ink, 17);
            Add($"Сырьё {p.Count}   Развитие {p.CardCount}   Тракт {p.Length}   Рыцари {p.Knights}", Muted, 13);
            if (i == _state.Longest) Add("Самый длинный тракт  +2", Gold);
            if (i == _state.Army) Add("Самое большое войско  +2", Gold);
        }
        if (_state.Phase == "Lobby") return;
        Add("Резерв", Gold, 18);
        Add(Describe(_state.Bank), Muted);
        Add($"Карт развития: {_state.Deck}", Muted);
        Add("Гавани", Gold, 18);
        Add("3:1 — любое сырьё. Ле, Гл, Ше, Зе, Ру — обмен указанного сырья 2:1. Нужна постройка на одном из двух концов причала.", Muted);
    }

    private static string Describe(int[] counts) => string.Join(" · ", Enumerable.Range(0, 5)
        .Where(i => counts[i] > 0).Select(i => $"{Protocol.Resources[i]} ×{counts[i]}"));

    private void Render()
    {
        Body.Clear();
        foreach (var b in new[] { TurnButton, PlayersButton, ChatButton })
        {
            bool active = b == (_tab == "Chat" ? ChatButton : _tab == "Players" ? PlayersButton : TurnButton);
            b.BackgroundColor = active ? Ink : Color.FromArgb("#EBD5AB");
            b.TextColor = active ? Colors.White : Ink;
        }
        Notice.Text = "";
        Notice.IsVisible = _tab != "Chat";
        ChatBar.IsVisible = _tab == "Chat";
        ChatButton.Text = _unread == 0 ? "Чат" : $"Чат · {_unread}";
        if (_tab == "Chat")
        {
            ChatButton.Text = "Чат";
            _unread = 0;
            if (_chat.Count == 0) Add("Сообщения видят все за столом.", Muted);
            foreach (string line in _chat) Add(line);
            Dispatcher.Dispatch(() => _ = Scroll.ScrollToAsync(0, Body.Height, false));
            return;
        }
        _ = Scroll.ScrollToAsync(0, 0, false);
        if (_tab == "Players") { Players(); return; }
        var s = _state;
        Add(s.Info, Gold, s.Phase == "Win" ? 25 : 16);
        if (s.Phase is "Lobby" or "Win") { Players(); return; }
        if (s.Players.Any(p => !p.Online))
        {
            Add("Пауза. Ждём возвращения игрока.");
            Players();
            return;
        }
        if (s.Offer is { } offer)
        {
            Add($"{s.Players[s.Turn].Name} отдаёт");
            Add(Describe(offer.Give!), Gold);
            Add($"Взамен от {s.Players[offer.Id].Name}");
            Add(Describe(offer.Take!), Gold);
            if (Can("Accept"))
            {
                Command("Принять", "Accept", primary: true);
                Command("Отказаться", "Reject");
            }
            if (Can("Cancel")) Command("Отменить обмен", "Cancel");
            return;
        }
        if (Can("Discard")) { Editor("Discard"); return; }
        if (s.Phase == "Discard") { Add("Ждём сброса лишних карт"); return; }
        if (s.Me != s.Turn)
        {
            Add("Сейчас ходит " + s.Players[s.Turn].Name, Muted);
            Players();
            Development();
            return;
        }
        if (_island.Mode != "")
        {
            Add(_island.Mode switch
            {
                "Move" => "Выберите новый гекс для разбойников",
                "Road" => "Нажмите на метку в середине ребра",
                "City" => "Выберите поселение для улучшения",
                _ => "Поставьте поселение на любой отмеченной вершине"
            }, null, 19);
            if (s.Phase == "Action") Body.Add(ActionButton("Назад", () =>
            {
                _island.Mode = "";
                Field.Invalidate();
                Render();
            }));
            return;
        }
        if (Can("Steal"))
        {
            Add("У кого забрать случайную карту?");
            foreach (int i in s.Moves["Steal"]) Command(s.Players[i].Name, "Steal", i);
            return;
        }
        if (Can("Roll"))
        {
            Add("Ваш бросок", Ink, 23);
            Add("Сырьё получат все, кто построил поселение или город у выпавшего номера.", Muted);
            Command("Бросить кубики", "Roll", primary: true);
        }
        if (Can("End"))
        {

            Add("Строительство", Gold, 18);
            Build("Дорога", "Road", "Лес и глина");
            Build("Поселение", "House", "Лес, глина, зерно, шерсть");
            Build("Город", "City", "3 руды и 2 зерна");
            Add("Обмен", Gold, 18);
            Body.Add(ActionButton("Банк и порты", () => Editor("Bank")));
            Body.Add(ActionButton("Торговля с игроком", () => Editor("Trade")));
            var buy = ActionButton("Развитие", () => _ = Send(new Message("Buy")));
            buy.IsEnabled = Can("Buy");
            buy.Opacity = buy.IsEnabled ? 1 : .45;
            Purchase(buy, "Руда, зерно и шерсть");
            Command("Завершить ход", "End", primary: true);
        }
        Development();
    }

    private void Build(string title, string type, string cost)
    {
        var button = ActionButton(title, () =>
        {
            _island.Mode = type;
            Field.Invalidate();
            Render();
        });
        button.IsEnabled = Can(type) && _state.Moves[type].Length > 0;
        button.Opacity = button.IsEnabled ? 1 : .45;
        Purchase(button, cost);
    }

    private void Development()
    {
        string[] actions = ["Knight", "Build", "Plenty", "Monopoly", "Point"];
        if (Me.CardCount == 0) return;
        Add("Ваши карты", Gold, 18);
        foreach (int i in Enumerable.Range(0, 5).Where(i => Me.Cards[i] > 0))
        {
            var row = new HorizontalStackLayout { Spacing = 10 };
            row.Add(Art(i + 5, 76));
            string type = actions[i];
            var button = ActionButton($"{Protocol.Cards[i]} ×{Me.Cards[i]}", () =>
            {
                if (type is "Plenty" or "Monopoly") Editor(type);
                else _ = Send(new Message(type));
            });
            button.VerticalOptions = LayoutOptions.Center;
            button.IsEnabled = Can(type);
            button.Opacity = button.IsEnabled ? 1 : .55;
            row.Add(button);
            Body.Add(row);
        }
        Add("Одна карта за ход, начиная со следующего хода после покупки. Очки учитываются сразу.", Muted, 13);
    }

    private void Editor(string type)
    {
        Body.Clear();
        foreach (var b in new[] { TurnButton, PlayersButton, ChatButton })
        {
            bool active = b == (_tab == "Chat" ? ChatButton : _tab == "Players" ? PlayersButton : TurnButton);
            b.BackgroundColor = active ? Ink : Color.FromArgb("#EBD5AB");
            b.TextColor = active ? Colors.White : Ink;
        }
        Notice.Text = "";
        _ = Scroll.ScrollToAsync(0, 0, false);
        if (type != "Discard") Body.Add(ActionButton("Назад", Render));
        if (type == "Monopoly")
        {
            Add("Забрать у всех игроков", Gold, 18);
            for (int i = 0; i < 5; i++) Command(Protocol.Resources[i], type, i);
            return;
        }
        var give = new int[5];
        var take = new int[5];
        if (type == "Bank") Add("Банк 4:1. С гаванью действует курс 3:1 или 2:1.", Muted);
        if (type != "Plenty") Amounts(type == "Discard" ? $"Сбросьте карт: {Me.Discard}" : "Отдаю", give, Me.Hand);
        if (type != "Discard") Amounts(type == "Plenty" ? "Возьмите две карты" : "Получаю", take,
            type == "Trade" ? [19,19,19,19,19] : _state.Bank);
        if (type == "Trade")
        {
            foreach (int i in Enumerable.Range(0, 4).Where(i => i != _state.Me))
                Body.Add(ActionButton("Предложить · " + _state.Players[i].Name,
                    () => _ = Send(new Message(type, i, Give: give, Take: take))));
        }
        else Body.Add(ActionButton("Подтвердить", () => _ = Send(new Message(type, Give: give, Take: take)), true));
    }

    private void Amounts(string title, int[] values, int[] limits)
    {
        Add(title, Gold, 18);
        foreach (int i in Enumerable.Range(0, 5))
        {
            var row = new Grid { ColumnDefinitions = Columns(), ColumnSpacing = 6 };
            var count = Caption("0", Gold);
            row.Add(Caption(Protocol.Resources[i]), 0);
            row.Add(ActionButton("−", () => count.Text = (values[i] = Math.Max(0, values[i] - 1)).ToString()), 1);
            row.Add(count, 2);
            row.Add(ActionButton("+", () => count.Text = (values[i] = Math.Min(limits[i], values[i] + 1)).ToString()), 3);
            Body.Add(row);
        }
    }

    private static ColumnDefinitionCollection Columns() => new()
    {
        new ColumnDefinition(GridLength.Star), new ColumnDefinition(48),
        new ColumnDefinition(26), new ColumnDefinition(48)
    };
}
