using ExiledToolkit.Kit;

namespace KitchenExpanded.Core;

/// <summary>Every line the mod shows a player, in English and Chinese.</summary>
public static class Texts
{
    /// <summary>A stove's package. {0} is the stove's name.</summary>
    public static readonly Phrase Package = new("{0} Package", "{0}包裹");

    /// <summary>A coloured package. {0} is the dye's colour, {1} the stove's name.</summary>
    public static readonly Phrase DyedPackage = new("{0} {1} Package", "{0}{1}包裹");

    // The unpack lines of a package. {0} is the package's name.
    public static readonly Phrase Unpack = new("Unpack {0}", "拆封 {0}");
    public static readonly Phrase Unpacking = new("Unpacking {0}...", "拆封 {0}中…");

    public static class Professional
    {
        public static readonly Phrase Name = new("Professional Stove", "商用灶台");

        public static readonly Phrase Description = new(
            "A big electric restaurant stove with two ovens, a griddle and a hood. Holds more ingredients, cooks faster and can make several dishes at once. Turn on its fuel backup and it burns fuel when the power is out.",
            "餐馆后厨用的大电灶台，带两个烤箱、一块铁板和抽油烟机。能放更多食材，做饭更快，还能一次做好几道菜。打开备用燃料后，停电时会烧燃料。");
    }

    /// <summary>The lines the mod adds to the stove's cooking screen.</summary>
    public static class Screen
    {
        /// <summary>The switch's label.</summary>
        public static readonly Phrase BackupLabel = new("Fuel backup", "备用燃料");

        /// <summary>Under the switch: what it does.</summary>
        public static readonly Phrase BackupLine = new("Burns the fuel below when the power is out.", "停电时烧下面的燃料。");

        // What the stove runs on now, or why it can't cook.
        public static readonly Phrase UsingPower = new("Runs on electricity.", "正在用电。");
        public static readonly Phrase UsingFuel = new("The power is out. Runs on fuel.", "停电了，正在烧燃料。");
        public static readonly Phrase NoPower = new("The power is out. Turn on fuel backup to cook with fuel.", "停电了。打开备用燃料就能烧燃料做饭。");
        public static readonly Phrase NoFuel = new("The power is out and there is no fuel. Add fuel to cook.", "停电了，也没有燃料。加燃料才能做饭。");

        /// <summary>The short text when a cook can't start: backup on, no power, no fuel.</summary>
        public static readonly Phrase StartNoFuel = new("The power is out and the stove has no fuel.", "停电了，灶台里也没有燃料。");

        /// <summary>Shown while the stove burns no fuel, so every fuel in it can be taken out.</summary>
        public static readonly Phrase TakeOut = new("Click a fuel to take it out.", "点击燃料即可取出。");
    }

    /// <summary>The game's eight dye colours, as its coloured packages name them.</summary>
    public static class DyeColours
    {
        public static readonly Phrase SageGreen = new("Sage Green", "鼠尾草绿");
        public static readonly Phrase Terracotta = new("Terracotta", "陶土橙");
        public static readonly Phrase CreamYellow = new("Cream Yellow", "奶油黄");
        public static readonly Phrase DuskBlue = new("Dusk Blue", "暮蓝");
        public static readonly Phrase CherryBlossom = new("Cherry Blossom", "樱花粉");
        public static readonly Phrase OatWhite = new("Oat White", "燕麦白");
        public static readonly Phrase MistPurple = new("Mist Purple", "雾紫");
        public static readonly Phrase OchreRed = new("Ochre Red", "赭红");
    }

    /// <summary>Why a list of item id:count pairs cannot be read. Each fills a slot in a line below.</summary>
    public static class ListProblems
    {
        public static readonly Phrase Empty = new("it lists no materials", "清单里没有材料");

        /// <summary>{0} is the pair as written.</summary>
        public static readonly Phrase NotAPair = new("'{0}' is not written as item id:count", "「{0}」没有写成「物品编号:数量」");

        /// <summary>{0} is the pair as written, {1} the most of one material.</summary>
        public static readonly Phrase OutOfRange = new("'{0}' needs an item id above 0 and a count from 1 to {1}", "「{0}」的物品编号要大于 0，数量要在 1 到 {1} 之间");

        /// <summary>{0} is the item id, {1} how many the list has in all, {2} the most of one material.</summary>
        public static readonly Phrase TooManyOfOne = new("item {0} is listed {1} times, more than {2}", "物品 {0} 一共列了 {1} 个，超过了 {2} 个");

        /// <summary>{0} is how many different materials the list has, {1} the most a recipe can show.</summary>
        public static readonly Phrase TooManyKinds = new("it lists {0} different materials, more than the {1} a recipe can show", "清单里有 {0} 种材料，超过了配方能显示的 {1} 种");
    }

    /// <summary>Mod Manager's notes on a stove's Materials setting when the stove can't use the list.</summary>
    public static class MaterialsNotes
    {
        public static readonly Phrase Empty = new("The list is empty, so the stove keeps its default materials.", "材料清单是空的，这台灶会改用默认材料。");

        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so the stove keeps its default materials.", "这份清单无法读取（{0}），这台灶会改用默认材料。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so the stove keeps its default materials.", "游戏里没有物品 {0}，这台灶会改用默认材料。");

        public static readonly Phrase Dye = new(
            "A dye cannot be one of the materials: picking a color adds one when crafting, so the stove keeps its default materials.",
            "染料不能作为材料：制作时选颜色会自动加上一份。这台灶会改用默认材料。");

        /// <summary>{0} is what the other recipe makes.</summary>
        public static readonly Phrase RecipeUses = new(
            "The game's {0} recipe takes exactly these materials. Two recipes cannot take the same materials, so this stove keeps its default materials.",
            "游戏里{0}的配方用的正是这些材料。两个配方不能用完全相同的材料，这台灶会改用默认材料。");

        public static readonly Phrase SomeRecipeUses = new(
            "A recipe the game already has takes exactly these materials. Two recipes cannot take the same materials, so this stove keeps its default materials.",
            "游戏里已有配方用的正是这些材料。两个配方不能用完全相同的材料，这台灶会改用默认材料。");

        /// <summary>{0} is the other stove.</summary>
        public static readonly Phrase OtherDefault = new(
            "These are the {0}'s default materials, which it keeps in case its own list cannot be used. Two recipes cannot take the same materials, so this stove keeps its default materials.",
            "这是{0}的默认材料，要留给它备用。两个配方不能用完全相同的材料，这台灶会改用默认材料。");

        /// <summary>{0} is the other stove.</summary>
        public static readonly Phrase OtherUses = new(
            "The {0} already takes exactly these materials. Two recipes cannot take the same materials, so this stove keeps its default materials.",
            "{0}已经用了完全相同的材料。两个配方不能用完全相同的材料，这台灶会改用默认材料。");
    }

    /// <summary>Mod Manager's notes on a stove's Returns setting.</summary>
    public static class ReturnsNotes
    {
        /// <summary>{0} is why, from <see cref="ListProblems"/>.</summary>
        public static readonly Phrase Unreadable = new("The list cannot be read ({0}), so taking the stove down gives back its Return percent share.", "这份清单无法读取（{0}），拆除时改按「Return percent」返还。");

        /// <summary>{0} is the item id.</summary>
        public static readonly Phrase NoSuchItem = new("The game has no item {0}, so taking the stove down gives back its Return percent share.", "游戏里没有物品 {0}，拆除时改按「Return percent」返还。");

        /// <summary>Under a blank Returns. {0} is the Return percent.</summary>
        public static readonly Phrase Blank = new("Follows Return percent: {0}% of the materials.", "按「Return percent」返还材料的 {0}%。");
    }
}
