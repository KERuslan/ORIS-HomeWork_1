using Catan.Shared;

namespace Catan.Server;

public sealed partial class GameState
{
    private static bool CanPay(int[] hand, int[] cost) => Range(5).All(i => hand[i] >= cost[i]);

    private static int[] Counts(int[]? values)
    {
        if (values is not { Length: 5 } || values.Any(x => x is < 0 or > 19))
            throw new InvalidOperationException("Неверное количество карт");
        return values;
    }

    private static void Transfer(int[] from, int[] to, int[] cost)
    {
        for (int i = 0; i < 5; i++)
        {
            from[i] -= cost[i];
            to[i] += cost[i];
        }
    }

    private void Take(int type, Player player, int count)
    {
        Data.Bank[type] -= count;
        player.Hand[type] += count;
    }

    private int[] Victims() => _board.Tiles[Data.Robber].Select(v => Math.Abs(Data.Houses[v]) - 1)
        .Where(i => i >= 0 && i != Data.Turn && Data.Players[i].Hand.Sum() > 0).Distinct().ToArray();

    private void Produce(int total)
    {
        _resume = "Action";
        Data.Phase = "Action";
        if (total == 7)
        {
            foreach (var p in Data.Players)
                p.Discard = p.Hand.Sum() > 7 ? p.Hand.Sum() / 2 : 0;
            Data.Phase = Data.Players.Any(p => p.Discard > 0) ? "Discard" : "Robber";
            return;
        }

        for (int r = 0; r < 5; r++)
        {
            var amounts = new int[4];
            foreach (int i in Range(19).Where(i => Data.Numbers[i] == total && i != Data.Robber && Data.Terrain[i] == r))
            foreach (int v in _board.Tiles[i])
            {
                int house = Data.Houses[v];
                if (house != 0) amounts[Math.Abs(house) - 1] += house > 0 ? 1 : 2;
            }
            if (amounts.Sum() > Data.Bank[r] && amounts.Count(x => x > 0) > 1) continue;
            for (int i = 0; i < 4; i++) Take(r, Data.Players[i], Math.Min(Data.Bank[r], amounts[i]));
        }
    }

    private string Play(Message m)
    {
        int card = 0;
        _resume = Data.Phase;
        switch (m.Type)
        {
            case "Knight":
                Current.Knights++;
                Data.Phase = "Robber";
                break;
            case "Build":
                card = 1;
                _free = Math.Min(2, 15 - Data.Roads.Count(x => x == Owner));
                Check(_free > 0 && Roads().Length > 0, "Нет места для дороги");
                Data.Phase = "Free";
                break;
            case "Plenty":
                card = 2;
                var take = Counts(m.Take);
                Check(take.Sum() == Math.Min(2, Data.Bank.Sum()) && CanPay(Data.Bank, take), "Выберите два доступных ресурса");
                Transfer(Data.Bank, Current.Hand, take);
                break;
            case "Monopoly":
                card = 3;
                Check(m.Id is >= 0 and < 5);
                foreach (var p in Data.Players.Where(p => p != Current))
                {
                    Current.Hand[m.Id] += p.Hand[m.Id];
                    p.Hand[m.Id] = 0;
                }
                break;
        }
        Current.Cards[card]--;
        _played = true;
        return Protocol.Cards[card];
    }

    private string Trade(Message m)
    {
        if (m.Type is "Cancel" or "Reject")
        {
            Data.Offer = null;
            return "обмен отменён";
        }
        var offer = Data.Offer ?? m;
        var give = Counts(offer.Give);
        var take = Counts(offer.Take);
        Check(give.Sum() > 0 && take.Sum() > 0 && Range(5).All(i => give[i] * take[i] == 0),
            "Выберите разные ресурсы для обмена");
        Check(CanPay(Current.Hand, give), "Не хватает сырья");

        if (m.Type == "Bank")
        {
            int units = 0;
            foreach (int r in Range(5))
            {
                int rate = 4;
                foreach (var (index, type) in _board.Ports)
                {
                    var e = _board.Edges[index];
                    if (Math.Abs(Data.Houses[e.A]) != Owner && Math.Abs(Data.Houses[e.B]) != Owner) continue;
                    if (type == r) rate = 2;
                    if (type == -1) rate = Math.Min(rate, 3);
                }
                Check(give[r] % rate == 0, $"{Protocol.Resources[r]} обменивается по курсу {rate}:1");
                units += give[r] / rate;
            }
            Check(units == take.Sum() && CanPay(Data.Bank, take), "Проверьте курс и запас банка");
            Transfer(Current.Hand, Data.Bank, give);
            Transfer(Data.Bank, Current.Hand, take);
            return "обмен с банком";
        }

        Check(offer.Id is >= 0 and < 4 && offer.Id != Data.Turn);
        if (m.Type == "Trade")
        {
            Data.Offer = new Message("Trade", offer.Id, Give: give, Take: take);
            return $"предложен обмен с {Data.Players[offer.Id].Name}";
        }

        var other = Data.Players[offer.Id];
        Check(CanPay(other.Hand, take), "Не хватает сырья");
        Transfer(Current.Hand, other.Hand, give);
        Transfer(other.Hand, Current.Hand, take);
        Data.Offer = null;
        return "обмен завершён";
    }

    private int Length(int owner)
    {
        var used = new HashSet<int>();
        var edges = Range(72).Where(i => Data.Roads[i] == owner).ToArray();
        int Walk(int v)
        {
            if (used.Count > 0 && Data.Houses[v] != 0 && Math.Abs(Data.Houses[v]) != owner) return 0;
            int best = 0;
            foreach (int i in edges)
            {
                var edge = _board.Edges[i];
                if (!edge.Has(v) || !used.Add(i)) continue;
                best = Math.Max(best, 1 + Walk(edge.Other(v)));
                used.Remove(i);
            }
            return best;
        }
        return edges.SelectMany(i => new[] { _board.Edges[i].A, _board.Edges[i].B })
            .Distinct().Select(Walk).DefaultIfEmpty().Max();
    }

    private static int Award(int[] scores, int previous, int min)
    {
        int best = scores.Max();
        if (best < min) return -1;
        if (previous >= 0 && scores[previous] == best) return previous;
        return scores.Count(x => x == best) == 1 ? Array.IndexOf(scores, best) : -1;
    }

    private void Score()
    {
        var players = Data.Players;
        foreach (int i in Range(4)) players[i].Length = Length(i + 1);
        Data.Longest = Award(players.Select(p => p.Length).ToArray(), Data.Longest, 5);
        Data.Army = Award(players.Select(p => p.Knights).ToArray(), Data.Army, 3);
        foreach (int i in Range(4))
        {
            players[i].Points = Data.Houses.Count(x => x == i + 1) + 2 * Data.Houses.Count(x => x == -i - 1)
                + (Data.Longest == i ? 2 : 0) + (Data.Army == i ? 2 : 0);
        }
        if (Current.Points + Current.Cards[4] < 10) return;
        Data.Phase = "Win";
        Data.Info = $"Победитель — {Current.Name}! Очки: {Current.Points + Current.Cards[4]}";
    }

    public byte[] Snapshot(Player viewer)
    {
        int id = Array.IndexOf(Data.Players, viewer);
        Data.Me = id;
        Data.Moves = Moves(id);
        var players = Data.Players;
        Data.Players = players.Select(p =>
        {
            bool show = p == viewer || Data.Phase == "Win";
            return new Player
            {
                Name = p.Name, Online = p.Online, Knights = p.Knights, Length = p.Length, Discard = p.Discard,
                Points = p.Points + (show ? p.Cards[4] : 0), Count = p.Hand.Sum(), CardCount = p.Cards.Sum(),
                Cards = show ? p.Cards : [], Hand = show ? p.Hand : []
            };
        }).ToArray();
        try
        {
            return Protocol.Pack(new Message("State", State: Data, Token: viewer.Token));
        }
        finally
        {
            Data.Players = players;
        }
    }
}
