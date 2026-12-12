namespace Catan.Controllers;

public static class AssetCatalog
{
    public static readonly (string Key, string Label)[] Icons =
    [
        ("wood", "Древесина"), ("brick", "Кирпич"), ("wool", "Шерсть"),
        ("grain", "Зерно"), ("ore", "Руда"), ("desert", "Пустыня"),
        ("road", "Дорога"), ("settlement", "Поселение"), ("city", "Город"),
        ("ship", "Корабль"), ("forest", "Гекс леса"), ("hills", "Гекс холмов"),
        ("pasture", "Гекс пастбища"), ("fields", "Гекс пашни"),
        ("mountains", "Гекс гор"), ("sand", "Гекс пустыни")
    ];
    public static readonly string[] Hexes = ["forest", "hills", "pasture", "fields", "mountains", "sand"];
    public static string IconPath(string key) => Hexes.Contains(key) ? $"/assets/hex-{key}.png" : $"/assets/{key}.svg";

    public static bool HasIcon(string key)
    {
        foreach (var icon in Icons)
        {
            if (icon.Key == key)
                return true;
        }
        return false;
    }

    public static bool HasHex(string key)
    {
        return Hexes.Contains(key);
    }
}
