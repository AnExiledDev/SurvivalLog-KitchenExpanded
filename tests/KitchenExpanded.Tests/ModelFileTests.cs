using System.IO.Compression;
using System.Numerics;
using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public class ModelFileTests
{
    private static byte[] Asset(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", name));

    private static readonly StoveKind Kind = StoveRows.Professional;

    private static readonly Model Stove = Glb.Read(Asset(Kind.ModelFile), StoveParts.Movers);

    private static IEnumerable<string> MaterialsOf(string part) => Stove.Parts.Single(p => p.Name == part).Meshes.Select(mesh => Stove.Materials[mesh.Material].Name);

    // The mod moves and lights parts by name, so a renamed one would stop the animation without a word.
    [Fact]
    public void EveryPartTheModMovesIsInTheModel()
    {
        Assert.All(StoveParts.Movers.Keys, name => Assert.NotEmpty(Stove.Parts.Single(part => part.Name == name).Meshes));
    }

    [Fact]
    public void EveryMaterialTheModLooksForIsUsed()
    {
        var used = Stove.Parts.SelectMany(part => part.Meshes).Select(mesh => Stove.Materials[mesh.Material].Name).ToHashSet();

        Assert.All(new[] { StoveParts.Painted, StoveParts.Glass, StoveParts.Flame, StoveParts.Element, StoveParts.OvenLamp, StoveParts.HoodLamp, StoveParts.Beacon, StoveParts.Digit }, name => Assert.Contains(name, used));
    }

    [Fact]
    public void FlamesAreFireOvensGlowAndTheTimerShowsDigits()
    {
        Assert.All(StoveParts.Dishes, dish =>
        {
            Assert.All(dish.Flames, flame => Assert.Equal(new[] { StoveParts.Flame }, MaterialsOf(flame)));
            Assert.Contains(StoveParts.Element, MaterialsOf(dish.Oven));
            Assert.Contains(StoveParts.OvenLamp, MaterialsOf(dish.Oven));
        });
        Assert.All(StoveParts.Digits, digit => Assert.Equal(new[] { StoveParts.Digit }, MaterialsOf(digit)));
    }

    // The timer reads left to right for someone in front of the stove, and each digit's left side shows its picture's left.
    [Fact]
    public void TheTimersDigitsRunLeftToRightAndAreNotMirrored()
    {
        var digits = StoveParts.Digits.Select(name => Stove.Parts.Single(part => part.Name == name)).ToList();
        var toTheRight = Math.Sign(digits[^1].Pivot.X - digits[0].Pivot.X);
        var mesh = digits[0].Meshes[0];
        var uvs = TimerDigits.Uvs(mesh, 0);
        var middle = uvs.Average(uv => uv.X);

        Assert.NotEqual(0, toTheRight);
        Assert.All(Enumerable.Range(0, uvs.Length), i => Assert.Equal(Math.Sign(mesh.Positions[i].X) * toTheRight, Math.Sign(uvs[i].X - middle)));
    }

    [Fact]
    public void TheStoveStandsOnTheGroundInTheMiddleOfItsTwoMetreSpot()
    {
        var (min, max) = Stove.Bounds();
        var centre = (min + max) / 2f;

        Assert.InRange(min.Y, -0.01f, 0.01f);
        Assert.InRange(max.X - min.X, 1.8f, 2f);
        Assert.InRange(max.Z - min.Z, 0.9f, 1.3f);
        Assert.InRange(Math.Abs(centre.X), 0f, 0.05f);
        Assert.InRange(Math.Abs(centre.Z), 0f, 0.05f);
    }

    [Fact]
    public void EveryMeshIsWholeAndPointsAtARealMaterial()
    {
        Assert.InRange(Stove.TriangleCount, 5000, 19000);

        foreach (var mesh in Stove.Parts.SelectMany(p => p.Meshes))
        {
            Assert.InRange(mesh.Material, 0, Stove.Materials.Count - 1);
            Assert.Equal(mesh.Positions.Length, mesh.Normals.Length);
            Assert.Equal(mesh.Positions.Length, mesh.Uvs.Length);
            Assert.Equal(0, mesh.Triangles.Length % 3);
            Assert.All(mesh.Triangles, index => Assert.InRange(index, 0, mesh.Positions.Length - 1));
        }
    }

    [Fact]
    public void EveryPictureInTheModelDecodes()
    {
        Assert.NotEmpty(Stove.Images);
        Assert.All(Stove.Images, image =>
        {
            var picture = Png.Decode(image);

            Assert.Equal(picture.Width * picture.Height * 4, picture.Rgba.Length);
        });
    }

    // The game's icons are 512 by 512, and the picture has to end before the edge or the stove looks cut off.
    [Fact]
    public void TheIconIsFullSizeAndNothingIsCutOff()
    {
        var icon = Png.Decode(Asset(Kind.IconFile));
        var mask = Png.Decode(Asset(Kind.IconMaskFile));

        Assert.Equal((512, 512), (icon.Width, icon.Height));
        Assert.Equal((512, 512), (mask.Width, mask.Height));

        for (var i = 0; i < 512; i++)
            Assert.All(new[] { i, 511 * 512 + i, i * 512, i * 512 + 511 }, p => Assert.Equal(0, icon.Rgba[p * 4 + 3]));
    }

    // Unity's axes mirror glTF's left to right, so a point on glTF's +X lands on Unity's -X.
    [Fact]
    public void ModelSpaceIsMirroredIntoUnitysHandedness()
    {
        Assert.Equal(new Vector3(-1, 2, 3), Glb.ToUnity(new Vector3(1, 2, 3)));
    }

    [Fact]
    public void ANonGlbFileIsRefused()
    {
        Assert.Throws<FormatException>(() => Glb.Read(new byte[40], StoveParts.Movers));
    }

    // A 3x2 picture whose rows use filters 1 (left), 2 (up), so the decoder must undo each against the right neighbour.
    [Fact]
    public void FilteredRowsDecodeToTheOriginalPixels()
    {
        var expected = new byte[]
        {
            10, 20, 30, 255, 15, 25, 35, 255, 20, 30, 40, 128,
            11, 21, 31, 255, 16, 26, 36, 254, 25, 35, 45, 120,
        };
        var raw = new List<byte> { 1 };

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[x] - (x >= 4 ? expected[x - 4] : 0)));

        raw.Add(2);

        for (var x = 0; x < 12; x++) raw.Add((byte)(expected[12 + x] - expected[x]));

        var picture = Png.Decode(MakePng(3, 2, raw.ToArray()));

        Assert.Equal(expected, picture.Rgba);
    }

    [Fact]
    public void AnInterlacedPngIsRefused()
    {
        var png = MakePng(1, 1, new byte[] { 0, 1, 2, 3, 4 }, interlace: 1);

        Assert.Throws<FormatException>(() => Png.Decode(png));
    }

    private static byte[] MakePng(int width, int height, byte[] filteredRows, byte interlace = 0)
    {
        using var file = new MemoryStream();

        file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        var header = new byte[13];

        BigEndian(header, 0, width);
        BigEndian(header, 4, height);
        header[8] = 8;
        header[9] = 6;
        header[12] = interlace;
        Chunk(file, "IHDR", header);

        using (var data = new MemoryStream())
        {
            using (var zlib = new ZLibStream(data, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(filteredRows);

            Chunk(file, "IDAT", data.ToArray());
        }

        Chunk(file, "IEND", Array.Empty<byte>());

        return file.ToArray();
    }

    // The decoder does not check chunk CRCs, so these are left zero.
    private static void Chunk(Stream file, string type, byte[] data)
    {
        var length = new byte[4];

        BigEndian(length, 0, data.Length);
        file.Write(length);
        file.Write(System.Text.Encoding.ASCII.GetBytes(type));
        file.Write(data);
        file.Write(new byte[4]);
    }

    private static void BigEndian(byte[] into, int at, int value)
    {
        into[at] = (byte)(value >> 24);
        into[at + 1] = (byte)(value >> 16);
        into[at + 2] = (byte)(value >> 8);
        into[at + 3] = (byte)value;
    }
}
