namespace Catan.Models;
[AttributeUsage(AttributeTargets.Class)]
public sealed class TableAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}

public abstract class Entity
{
    public int Id { get; set; }
}

[Table("articles")]
public sealed class Article : Entity
{
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Body { get; set; } = "";
    public string Category { get; set; } = "";
    public bool Published { get; set; }
}

[Table("resources")]
public sealed class Resource : Entity
{
    public string Name { get; set; } = "";
    public string Details { get; set; } = "";
    public string Terrain { get; set; } = "";
    public string Hex { get; set; } = "forest";
    public string HexDetails { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "";
}

[Table("rooms")]
public sealed class Room : Entity
{
    public string Name { get; set; } = "";
    public string Host { get; set; } = "";
    public string Description { get; set; } = "";
    public int Capacity { get; set; } = 6;
    public string Status { get; set; } = "Набор игроков";
}

[Table("users")]
public sealed class User : Entity
{
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "admin";
}
