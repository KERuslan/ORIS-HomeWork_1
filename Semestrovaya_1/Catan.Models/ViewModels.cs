namespace Catan.Models;

// models prepared for html templates
public class ErrorPageModel
{
    public string Code { get; set; } = "404";
    public string Message { get; set; } = "";
}

public class ResourceCard
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Terrain { get; set; } = "";
    public string Description { get; set; } = "";
    public string Details { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Hex { get; set; } = "";
    public string HexDetails { get; set; } = "";
    public string Image { get; set; } = "";
}

public class HomePageModel
{
    public List<Article> Articles { get; set; } = new List<Article>();
    public List<ResourceCard> Resources { get; set; } = new List<ResourceCard>();
    public int Rooms { get; set; }
}

public class AdminRow
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Detail { get; set; } = "";
    public string Status { get; set; } = "";
}

public class AdminPageModel
{
    public string Kind { get; set; } = "";
    public List<AdminRow> Rows { get; set; } = new List<AdminRow>();
    public int Count { get; set; }
    public bool Saved { get; set; }
}

public class EditorPageModel
{
    public string Kind { get; set; } = "";
    public int Id { get; set; }
    public List<EditorField> Fields { get; set; } = new List<EditorField>();
}

public class EditorField
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public string Value { get; set; } = "";
    public int MaxLength { get; set; } = 254;
    public bool Required { get; set; } = true;
    public bool Long { get; set; }
    public bool Check { get; set; }
    public bool Checked { get; set; }
    public bool Picker { get; set; }
    public List<IconChoice> Choices { get; set; } = new List<IconChoice>();
}

public class IconChoice
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public string Image { get; set; } = "";
    public string Field { get; set; } = "";
    public bool Selected { get; set; }
}
