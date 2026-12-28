using System;
using System.Globalization;
using System.Text;
using ExiledToolkit.Kit;

namespace KitchenExpanded.Core;

/// <summary>
/// What the cooking screen shows for one of our stoves: the fuel backup switch, what the stove runs on now, and whether
/// the fuel in its first slot can be taken out.
/// </summary>
/// <param name="Id">The stove's id in the loaded save.</param>
/// <param name="IsBackupOn">Whether its fuel backup is on.</param>
/// <param name="Source">What it runs on now, or why it can't cook.</param>
/// <param name="CanTakeFirst">
/// Whether the first fuel slot can be taken out. The game only offers the slots behind it, since the first one is
/// burning on a fuel stove. On ours it burns only while the backup runs the stove.
/// </param>
public sealed record StoveScreen(long Id, bool IsBackupOn, Source Source, bool CanTakeFirst)
{
    /// <summary>The screen as page.js reads it. Ids go as text, so a big one stays exact in JavaScript.</summary>
    public string Json(bool isChinese)
    {
        var json = new StringBuilder("{\"id\":");

        AppendString(json, Id.ToString(CultureInfo.InvariantCulture));
        json.Append(",\"on\":").Append(IsBackupOn ? "true" : "false");
        json.Append(",\"take\":").Append(CanTakeFirst ? "true" : "false");
        json.Append(",\"problem\":").Append(StoveSource.Cooks(Source) ? "false" : "true");
        json.Append(",\"fuel\":").Append(Source == Source.Fuel ? "true" : "false");
        json.Append(",\"label\":");
        AppendString(json, Texts.Screen.BackupLabel.Pick(isChinese));
        json.Append(",\"line\":");
        AppendString(json, Texts.Screen.BackupLine.Pick(isChinese));
        json.Append(",\"status\":");
        AppendString(json, Status(Source).Pick(isChinese));
        json.Append(",\"tip\":");
        AppendString(json, Texts.Screen.TakeOut.Pick(isChinese));
        json.Append('}');

        return json.ToString();
    }

    public static Phrase Status(Source source) => source switch
    {
        Source.Electric => Texts.Screen.UsingPower,
        Source.Fuel => Texts.Screen.UsingFuel,
        Source.PausedNoPower => Texts.Screen.NoPower,
        Source.PausedNoFuel => Texts.Screen.NoFuel,
        _ => throw new ArgumentOutOfRangeException(nameof(source), source, null),
    };

    private static void AppendString(StringBuilder json, string text)
    {
        json.Append('"');

        foreach (var c in text)
        {
            if (c == '"' || c == '\\') json.Append('\\').Append(c);
            else if (c < ' ' || c > '~') json.Append("\\u").Append(((int)c).ToString("x4"));
            else json.Append(c);
        }

        json.Append('"');
    }
}
