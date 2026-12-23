using System;
using System.Linq;
using System.Numerics;

namespace KitchenExpanded.Core;

/// <summary>The oven timer's five places, hh:mm. The digits' picture has twelve cells side by side: 0 to 9, a colon and a blank.</summary>
public static class TimerDigits
{
    public const int Places = 5;
    public const int Cells = 12;

    private const int Colon = 10;
    private const int MostHours = 99;

    // A digit stops just short of its cell's edge, so its neighbour does not bleed in.
    private const float CellEdge = 0.04f;

    /// <summary>The picture cell for one place of the timer.</summary>
    public static int Cell(int minutes, int place)
    {
        var shown = Math.Clamp(minutes, 0, MostHours * 60 + 59);

        return place switch
        {
            0 => shown / 600,
            1 => shown / 60 % 10,
            2 => Colon,
            3 => shown % 60 / 10,
            _ => shown % 10,
        };
    }

    /// <summary>A digit's picture coordinates for a cell. Its left points go to the cell's left edge and the others to its right.</summary>
    public static Vector2[] Uvs(ModelMesh digit, int cell) =>
        digit.Uvs.Select((uv, i) => new Vector2((cell + (digit.Positions[i].X > 0f ? 1f - CellEdge : CellEdge)) / Cells, uv.Y)).ToArray();
}
