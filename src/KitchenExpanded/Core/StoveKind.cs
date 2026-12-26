using System;
using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace KitchenExpanded.Core;

/// <summary>The ids of one stove's rows: the recipe crafts the package item, whose unpack action and effect place the furniture, and the furniture points at the cook row.</summary>
public sealed record RowIds(int Item, int Furniture, int Cook, int Recipe, int Action, int Effect);

/// <summary>
/// What the player sets for one stove. Dishes is how many dishes one pot makes before the Cooking level at which the
/// game allows several on any stove. SideBySide makes those dishes take as long as the slowest one, not all of them
/// added up. Materials is written as id:count pairs, "20102:1, 20104:1". Returns is what taking the stove down gives
/// back, written the same way: blank gives back ReturnPercent of the materials, "none" nothing. PowerUse is what it
/// draws from the base's power while it cooks on electricity; FuelUse is how fast it burns fuel when it cooks on its
/// fuel backup.
/// </summary>
public sealed record StoveSettings(
    int MaxIngredients,
    float CookSpeed,
    int QualityBonus,
    float FuelUse,
    int Dishes,
    bool SideBySide,
    string Materials,
    int CraftLevel,
    int ShopPrice,
    int ShopStock,
    int ReturnPercent = MaterialList.DefaultReturnPercent,
    string Returns = "",
    int PowerUse = StoveRows.ElectricOvenPower);

/// <summary>One stove the mod adds: its own ids, model and text, and the settings it starts with. Everything else is the Large Stove's.</summary>
public sealed record StoveKind
{
    public Phrase Title { get; init; }

    public Phrase Description { get; init; }

    /// <summary>The English name, for the log.</summary>
    public string Name => Title.En;

    /// <summary>"Professional": the middle of each text key, KitchenExpanded_Professional_Name.</summary>
    public string Part { get; init; } = "";

    public RowIds Ids { get; init; } = new(0, 0, 0, 0, 0, 0);

    /// <summary>The Large Stove: the rows ours are copied from, and the ids a save writes in place of ours.</summary>
    public RowIds Stock => StoveRows.LargeGas;

    /// <summary>The prefab the furniture row names. The game has none by this name; the mod hands it the stove's own model.</summary>
    public string ResName { get; init; } = "";

    /// <summary>The model inside the DLL.</summary>
    public string ModelFile { get; init; } = "";

    /// <summary>The icon inside the DLL, and its file name where the web UI looks for it.</summary>
    public string IconFile { get; init; } = "";

    /// <summary>The icon's mask inside the DLL: white where the stove takes a dye.</summary>
    public string IconMaskFile => IconFile.Replace(".png", "_Mask.png");

    /// <summary>Where the web UI finds the icon, written the way the game writes its own (from a page two folders below WebUI).</summary>
    public string WebIcon => "../../" + StoveRows.WebIconFolder + "/" + IconFile;

    /// <summary>What the save's name field starts with while this stove is saved as a Large Stove.</summary>
    public string SaveMarker => $"{SaveTwin.MarkerStart}.{Part}:";

    public StoveSettings Defaults { get; init; } = new(0, 1f, 0, 0f, 1, false, "", 0, 0, 0);

    public string Key(string part) => $"KitchenExpanded_{Part}_{part}";

    /// <summary>Its section of the settings, ProfessionalStove.</summary>
    public string Section => Part + "Stove";

    /// <summary>The names and descriptions its rows point at, under their text keys.</summary>
    public IReadOnlyList<Text> Lines
    {
        get
        {
            var package = Texts.Package.With(Title);

            return new[]
            {
                new Text(Key("Package"), package),
                new Text(Key("Name"), Title),
                new Text(Key("Des"), Description),
                new Text(Key("Unpack"), Texts.Unpack.With(package)),
                new Text(Key("Unpacking"), Texts.Unpacking.With(package)),
            };
        }
    }
}
