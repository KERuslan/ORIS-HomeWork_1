using Catan.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Catan.Server.UnitTests;

[TestClass]
public sealed class GameStateTests
{
    private readonly GameState _game = new(new Random(25));
    private State Data => _game.Data;

    private void Start()
    {
        foreach (string name in new[] { "Alex", "Иван", "Мария", "Kate" }) _game.Join(name);
    }

    private void Setup()
    {
        Start();
        foreach (int i in new[] { 0,1,2,3,3,2,1,0 })
        {
            Assert.AreEqual(i, Data.Turn);
            _game.Apply(i, new Message("House", _game.Moves(i)["House"][0]));
            _game.Apply(i, new Message("Road", _game.Moves(i)["Road"][0]));
        }
    }

    [TestMethod]
    public void Board_HasCorrectSize()
    {
        var board = new Board();
        Assert.AreEqual(54, board.Nodes.Count);
        Assert.AreEqual(72, board.Edges.Count);
        Assert.AreEqual(18, board.Ports.Keys.SelectMany(i => new[] { board.Edges[i].A, board.Edges[i].B }).Distinct().Count());
        Assert.AreEqual(19, board.Tiles.Count);
    }

    [TestMethod]
    public void Join_RejectsDuplicateName()
    {
        _game.Join("Иван");
        Assert.ThrowsException<InvalidOperationException>(() => _game.Join(" иВАН "));
    }

    [TestMethod]
    public void Join_RejectsFifthPlayer()
    {
        Start();
        Assert.ThrowsException<InvalidOperationException>(() => _game.Join("Max"));
    }

    [TestMethod]
    public void Leave_ReservesSeatAndPausesGame()
    {
        Start();
        var player = Data.Players[2];
        _game.Leave(player);
        Assert.AreEqual(0, _game.Moves(0).Count);
        Assert.ThrowsException<InvalidOperationException>(() => _game.Join(player.Name));
        Assert.AreSame(player, _game.Join(player.Name, player.Token));
        Assert.IsTrue(_game.Moves(0).ContainsKey("House"));
    }

    [TestMethod]
    public void Setup_UsesReverseOrderAndDistanceRule()
    {
        Setup();
        Assert.AreEqual("Roll", Data.Phase);
        Assert.AreEqual(8, Data.Roads.Count(i => i != 0));
        Assert.IsTrue(Data.Players.All(p => p.Hand.Sum() > 0));
        Assert.IsFalse(new Board().Edges.Any(e => Data.Houses[e.A] != 0 && Data.Houses[e.B] != 0));
        Assert.ThrowsException<InvalidOperationException>(() => _game.Apply(1, new Message("Roll")));
    }

    [TestMethod]
    public void Trade_RequiresAcceptance()
    {
        Setup();
        Data.Phase = "Action";
        Data.Players[0].Hand = [1,0,0,0,0];
        Data.Players[1].Hand = [0,1,0,0,0];
        _game.Apply(0, new Message("Trade", 1, Give: [1,0,0,0,0], Take: [0,1,0,0,0]));
        Assert.ThrowsException<InvalidOperationException>(() => _game.Apply(2, new Message("Accept")));
        _game.Apply(1, new Message("Accept"));
        Assert.AreEqual(1, Data.Players[0].Hand[1]);
        Assert.AreEqual(1, Data.Players[1].Hand[0]);
    }

    [TestMethod]
    public void Bank_UsesSpecialPort()
    {
        Start();
        var board = new Board();
        int edge = board.Ports.First(p => p.Value == 0).Key;
        Data.Houses[board.Edges[edge].A] = 1;
        Data.Phase = "Action";
        Data.Players[0].Hand[0] = 2;
        _game.Apply(0, new Message("Bank", Give: [2,0,0,0,0], Take: [0,1,0,0,0]));
        Assert.AreEqual(1, Data.Players[0].Hand[1]);
    }

    [TestMethod]
    public void Development_RestrictsNewCardsAndSecondPlay()
    {
        Setup();
        var p = Data.Players[0];
        p.Cards = [0,0,1,1,0];
        p.Bought[2] = 1;
        Assert.IsFalse(_game.Moves(0).ContainsKey("Plenty"));
        _game.Apply(0, new Message("Monopoly", 0));
        Assert.IsFalse(_game.Moves(0).ContainsKey("Plenty"));
        Assert.IsTrue(Data.Players.Skip(1).All(x => x.Hand[0] == 0));
    }

    [TestMethod]
    public void Knight_GrantsLargestArmy()
    {
        Setup();
        Data.Players[0].Knights = 2;
        Data.Players[0].Cards[0] = 1;
        _game.Apply(0, new Message("Knight"));
        Assert.AreEqual(0, Data.Army);
        Assert.AreEqual("Robber", Data.Phase);
        Assert.IsFalse(_game.Moves(0)["Move"].Contains(Data.Robber));
    }

    [TestMethod]
    public void Road_CountsEachEdgeOnce()
    {
        Start();
        Data.Phase = "Action";
        Array.Fill(Data.Roads, 1, 0, 6);
        _game.Apply(0, new Message("End"));
        Assert.AreEqual(6, Data.Players[0].Length);
        Assert.AreEqual(0, Data.Longest);
    }

    [TestMethod]
    public void City_EndsGameAtTenPoints()
    {
        Start();
        Data.Phase = "Action";
        Data.Houses[0] = 1;
        Data.Houses[1] = Data.Houses[2] = Data.Houses[3] = -1;
        Data.Players[0].Cards[4] = 2;
        Data.Players[0].Hand = [0,0,0,2,3];
        _game.Apply(0, new Message("City"));
        Assert.AreEqual("Win", Data.Phase);
        StringAssert.Contains(Data.Info, "Alex");
        Assert.AreEqual(0, _game.Moves(0).Count);
    }

    [TestMethod]
    public async Task Protocol_SeparatesFramesAndHidesCards()
    {
        Setup();
        using var stream = new MemoryStream([.._game.Snapshot(Data.Players[0]), ..Protocol.Pack(new Message("Roll"))]);
        var state = (await Protocol.ReadAsync(stream)).State!;
        Assert.AreEqual(0, state.Players[1].Hand.Length);
        Assert.AreEqual(5, state.Players[0].Hand.Length);
        Assert.AreEqual("Roll", (await Protocol.ReadAsync(stream)).Type);
    }

    [TestMethod]
    public void Discard_RequiresHalfAndReturnsCardsToBank()
    {
        Start();
        Data.Phase = "Discard";
        var p = Data.Players[2];
        p.Hand = [4,5,0,0,0];
        p.Discard = 4;
        Data.Bank = [15,14,19,19,19];
        Assert.ThrowsException<InvalidOperationException>(() =>
            _game.Apply(2, new Message("Discard", Give: [1,2,0,0,0])));
        _game.Apply(2, new Message("Discard", Give: [1,3,0,0,0]));
        Assert.AreEqual(5, p.Hand.Sum());
        Assert.AreEqual(90, Data.Bank.Sum());
        Assert.AreEqual("Robber", Data.Phase);
    }

    [TestMethod]
    public async Task Protocol_RejectsInvalidLength()
    {
        using var stream = new MemoryStream([0, 1, 0, 1]);
        await Assert.ThrowsExceptionAsync<InvalidDataException>(() => Protocol.ReadAsync(stream));
    }
}
