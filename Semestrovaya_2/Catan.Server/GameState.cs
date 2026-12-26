using Catan.Shared;

namespace Catan.Server;

public sealed partial class GameState
{
    private readonly Board _board = new();
    private readonly Stack<int> _deck = new(Enumerable.Repeat(0, 14)
        .Concat([1, 1, 2, 2, 3, 3, 4, 4, 4, 4, 4]).OrderBy(_ => Random.Shared.Next()));
    private readonly Random _random;
    private static readonly int[] Order = [0, 1, 2, 3, 3, 2, 1, 0];
    private static readonly int[] Road = [1, 1, 0, 0, 0];
    private static readonly int[] House = [1, 1, 1, 1, 0];
    private static readonly int[] City = [0, 0, 0, 2, 3];
    private static readonly int[] Card = [0, 0, 1, 1, 1];
    private int _step;
    private int _node;
    private int _free;
    private bool _played;
    private string _resume = "Action";
    public State Data { get; } = new();
    private Player Current => Data.Players[Data.Turn];
    private int Owner => Data.Turn + 1;
    private static IEnumerable<int> Range(int n) => Enumerable.Range(0, n);

    public GameState(Random? random = null)
    {
        _random = random ?? Random.Shared;
        int[] land = [0,0,0,0,1,1,1,2,2,2,2,3,3,3,3,4,4,4,5];
        _random.Shuffle(land);
        Data.Terrain = land;
        Data.Robber = Array.IndexOf(land, 5);
        Data.Numbers = new int[19];
        int[] order = [0,1,2,6,11,15,18,17,16,12,7,3,4,5,10,14,13,8,9];
        int[] tokens = [5,2,6,3,8,10,9,12,11,4,8,10,9,4,5,6,3,11];
        int index = 0;
        foreach (int i in order)
            if (i != Data.Robber) Data.Numbers[i] = tokens[index++];
    }

    public Player Join(string name, string? token = null)
    {
        name = name.Trim().Normalize();
        Check(name.Length is >= 1 and <= 18 && name.All(c => char.IsLetterOrDigit(c) || c is '-' or '_'),
            "Ник должен содержать от 1 до 18 букв, цифр, дефисов или подчёркиваний");
        var player = Data.Players.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (player != null)
        {
            Check(!player.Online && player.Token == token, "Ник уже занят");
            player.Online = true;
            return player;
        }

        Check(Data.Players.Length < 4, "Все четыре места заняты");
        player = new Player { Name = name };
        Data.Players = [.. Data.Players, player];
        if (Data.Players.Length == 4)
        {
            Data.Phase = "Setup";
            Data.Info = "Поставьте поселение, затем дорогу";
        }
        return player;
    }

    public void Leave(Player player)
    {
        player.Online = false;
        if (Data.Phase == "Lobby") Data.Players = Data.Players.Where(p => p != player).ToArray();
    }

    public static void Check(bool condition, string error = "Сейчас так ходить нельзя")
    {
        if (!condition) throw new InvalidOperationException(error);
    }

    private bool Connected(int v) => Math.Abs(Data.Houses[v]) == Owner ||
        Data.Houses[v] == 0 && _board.Edges.Where((e, i) => e.Has(v) && Data.Roads[i] == Owner).Any();

    private int[] Roads() => Range(72).Where(i =>
    {
        var e = _board.Edges[i];
        return Data.Roads[i] == 0 && (Data.Phase == "FirstRoad" ? e.Has(_node) : Connected(e.A) || Connected(e.B));
    }).ToArray();

    private int[] Houses() => Range(54).Where(v => Data.Houses[v] == 0 &&
        (Data.Phase == "Setup" || Connected(v)) &&
        _board.Edges.Where(e => e.Has(v)).All(e => Data.Houses[e.Other(v)] == 0)).ToArray();

    public Dictionary<string, int[]> Moves(int id)
    {
        var moves = new Dictionary<string, int[]>();
        if (Data.Players.Length != 4 || Data.Players.Any(p => !p.Online) || Data.Phase == "Win") return moves;
        if (Data.Players[id].Discard > 0) moves["Discard"] = [];
        if (id != Data.Turn)
        {
            if (Data.Offer?.Id == id) moves["Accept"] = moves["Reject"] = [];
            return moves;
        }

        if (Data.Offer != null)
        {
            moves["Cancel"] = [];
            return moves;
        }

        switch (Data.Phase)
        {
            case "Setup": moves["House"] = Houses(); break;
            case "FirstRoad": case "Free": moves["Road"] = Roads(); break;
            case "Robber": moves["Move"] = Range(19).Where(i => i != Data.Robber).ToArray(); break;
            case "Steal": moves["Steal"] = Victims(); break;
            case "Roll": moves["Roll"] = []; break;
            case "Action":
                if (CanPay(Current.Hand, Road) && Data.Roads.Count(x => x == Owner) < 15)
                    moves["Road"] = Roads();
                if (CanPay(Current.Hand, House) && Data.Houses.Count(x => x == Owner) < 5)
                    moves["House"] = Houses();
                if (CanPay(Current.Hand, City) && Data.Houses.Count(x => x == -Owner) < 4)
                    moves["City"] = Range(54).Where(i => Data.Houses[i] == Owner).ToArray();
                if (CanPay(Current.Hand, Card) && _deck.Count > 0) moves["Buy"] = [];
                moves["Trade"] = moves["Bank"] = moves["End"] = [];
                break;
        }
        if (!_played && Data.Phase is "Roll" or "Action")
        {
            string[] names = ["Knight", "Build", "Plenty", "Monopoly"];
            for (int i = 0; i < 4; i++)
                if (Current.Cards[i] > Current.Bought[i]) moves[names[i]] = [];
        }
        return moves;
    }

    public void Apply(int id, Message m)
    {
        var moves = Moves(id);
        Check(m.Type != null && moves.ContainsKey(m.Type));
        if (m.Type is "Road" or "House" or "City" or "Move" or "Steal")
            Check(moves[m.Type].Contains(m.Id), "Выберите подсвеченное место");

        var player = Data.Players[id];
        int n = m.Id;
        string action = "";
        switch (m.Type)
        {
            case "House":
                if (Data.Phase == "Setup")
                {
                    _node = n;
                    Data.Phase = "FirstRoad";
                    if (_step >= 4)
                        foreach (int t in Range(19).Where(t => _board.Tiles[t].Contains(n) && Data.Terrain[t] != 5))
                            Take(Data.Terrain[t], player, 1);
                }
                else Transfer(player.Hand, Data.Bank, House);
                Data.Houses[n] = Owner;
                action = "новое поселение";
                break;
            case "Road":
                Data.Roads[n] = Owner;
                if (Data.Phase == "FirstRoad")
                {
                    _step++;
                    Data.Turn = _step == 8 ? 0 : Order[_step];
                    Data.Phase = _step == 8 ? "Roll" : "Setup";
                }
                else if (Data.Phase == "Free")
                {
                    if (--_free == 0 || Roads().Length == 0) Data.Phase = _resume;
                }
                else Transfer(player.Hand, Data.Bank, Road);
                action = "построена дорога";
                break;
            case "City":
                Transfer(player.Hand, Data.Bank, City);
                Data.Houses[n] = -Owner;
                action = "поселение стало городом";
                break;
            case "Roll":
                Data.Dice = [_random.Next(1, 7), _random.Next(1, 7)];
                Data.Roll++;
                Produce(Data.Dice.Sum());
                action = $"выпало {Data.Dice.Sum()}";
                break;
            case "Discard":
                var drop = Counts(m.Give);
                Check(drop.Sum() == player.Discard && CanPay(player.Hand, drop), "Проверьте количество карт");
                Transfer(player.Hand, Data.Bank, drop);
                player.Discard = 0;
                if (Data.Players.All(p => p.Discard == 0)) Data.Phase = "Robber";
                action = "карты сброшены";
                break;
            case "Move":
                Data.Robber = n;
                Data.Phase = Victims().Length > 0 ? "Steal" : _resume;
                action = "разбойники переместились";
                break;
            case "Steal":
                var hand = Data.Players[n].Hand;
                int resource = Range(5).SelectMany(i => Enumerable.Repeat(i, hand[i])).ElementAt(_random.Next(hand.Sum()));
                hand[resource]--;
                player.Hand[resource]++;
                Data.Phase = _resume;
                action = $"получена карта от {Data.Players[n].Name}";
                break;
            case "Buy":
                Transfer(player.Hand, Data.Bank, Card);
                int card = _deck.Pop();
                player.Cards[card]++;
                player.Bought[card]++;
                Data.Deck--;
                action = "куплена карта развития";
                break;
            case "End":
                Array.Clear(player.Bought);
                _played = false;
                Data.Turn = (id + 1) % 4;
                Data.Phase = "Roll";
                action = "ход завершён";
                break;
            case "Bank": case "Trade": case "Accept": case "Reject": case "Cancel":
                action = Trade(m);
                break;
            default:
                action = Play(m);
                break;
        }

        Data.Info = $"{player.Name} · {action}";
        Score();
    }
}
