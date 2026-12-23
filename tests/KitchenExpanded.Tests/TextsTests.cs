using ExiledToolkit.Kit;
using KitchenExpanded.Core;
using Xunit;

namespace KitchenExpanded.Tests;

public sealed class TextsTests
{
    // A line with its Chinese missing, or a {0} only one language has, shows the player a broken sentence.
    [Fact]
    public void EveryLineHasBothLanguagesWithTheSameSlots()
    {
        Assert.NotEmpty(TextsCheck.Collect(typeof(Texts)));
        Assert.Empty(TextsCheck.Problems(typeof(Texts)));
    }

    // The package and unpack lines are built from the stove's name, so each language has to get its own name.
    [Fact]
    public void APackageAndItsUnpackLinesNameTheStoveInEachLanguage()
    {
        var lines = StoveRows.Professional.Lines.ToDictionary(line => line.Key);

        Assert.Equal("Professional Stove Package", lines["KitchenExpanded_Professional_Package"].En);
        Assert.Equal("商用灶台包裹", lines["KitchenExpanded_Professional_Package"].Zh);
        Assert.Equal("Unpack Professional Stove Package", lines["KitchenExpanded_Professional_Unpack"].En);
        Assert.Equal("拆封 商用灶台包裹", lines["KitchenExpanded_Professional_Unpack"].Zh);
        Assert.Equal("Unpacking Professional Stove Package...", lines["KitchenExpanded_Professional_Unpacking"].En);
        Assert.Equal("拆封 商用灶台包裹中…", lines["KitchenExpanded_Professional_Unpacking"].Zh);
    }

    // The Chinese note on a list that can't be read says what is wrong with it, like the English one.
    [Fact]
    public void AnUnreadableListSaysWhyInEachLanguage()
    {
        var (_, problem) = MaterialList.Choose("20102", StoveRows.Professional, _ => true, _ => null, Array.Empty<(StoveKind, IReadOnlyList<int>, bool)>());

        Assert.Equal("The list cannot be read ('20102' is not written as item id:count), so the stove keeps its default materials.", problem!.Reason.En);
        Assert.Equal("这份清单无法读取（「20102」没有写成「物品编号:数量」），这台灶会改用默认材料。", problem.Reason.Zh);
    }
}
