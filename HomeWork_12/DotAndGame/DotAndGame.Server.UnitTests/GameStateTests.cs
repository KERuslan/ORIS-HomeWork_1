using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public sealed class GameStateTests
{
    private readonly GameState _state = new();

    [TestMethod]
    public void AddPlayer_FirstPlayerGetsRed()
    {
        var player = _state.AddPlayer("Alex");
        Assert.AreEqual("#E74C3C", player.Color);
    }

    [TestMethod]
    public void AddPlayer_AssignsDifferentColors()
    {
        var player = _state.AddPlayer("Alex");
        Assert.AreNotEqual(player.Color, _state.AddPlayer("Maria").Color);
    }

    [TestMethod]
    public void AddPoint_UsesPlayerColor()
    {
        var player = _state.AddPlayer("Alex");
        var point = _state.AddPoint(player.Id, 0.3f, 0.5f);
        Assert.AreEqual(player.Color, point.Color);
    }

    [TestMethod]
    public void AddPoint_SetsPlayerId()
    {
        var player = _state.AddPlayer("Alex");
        var point = _state.AddPoint(player.Id, 0.3f, 0.5f);
        Assert.AreEqual(player.Id, point.PlayerId);
    }

    [TestMethod]
    public void RemovePlayer_KeepsOwnerPointsAndColor()
    {
        var player = _state.AddPlayer("Alex");
        var point = _state.AddPoint(player.Id, 0.3f, 0.5f);
        _state.AddPlayer("Maria");
        _state.RemovePlayer(player.Id);
        Assert.AreSame(point, _state.Points.Single());
        Assert.AreEqual(player.Color, point.Color);
    }

    [TestMethod]
    public void RemovePlayer_KeepsOtherPlayerPoints()
    {
        var player = _state.AddPlayer("Alex");
        var point = _state.AddPoint(player.Id, 0.3f, 0.5f);
        var other = _state.AddPlayer("Maria");
        _state.RemovePlayer(other.Id);
        Assert.AreSame(point, _state.Points.Single());
    }

    [TestMethod]
    public void RemovePlayer_LastPlayerClearsField()
    {
        var player = _state.AddPlayer("Alex");
        _state.AddPoint(player.Id, 0.3f, 0.5f);
        _state.RemovePlayer(player.Id);
        Assert.AreEqual(0, _state.Points.Count);
    }

    [TestMethod]
    public void AddPlayer_StartsNewSessionAfterLastPlayerLeaves()
    {
        var player = _state.AddPlayer("Alex");
        _state.AddPoint(player.Id, 0.3f, 0.5f);
        _state.RemovePlayer(player.Id);
        var next = _state.AddPlayer("Ivan");
        Assert.AreEqual(player.Color, next.Color);
        Assert.AreEqual(0, _state.Points.Count);
        Assert.AreEqual(1, _state.Players.Count);
    }

    [TestMethod]
    public void AddPlayer_ExtendsPaletteWithoutDuplicates()
    {
        _state.AddPlayer("Alex");
        for (int i = 0; i < 10; i++) _state.AddPlayer(i.ToString());
        Assert.AreEqual(11, _state.Players.Select(p => p.Color).Distinct().Count());
    }
}


