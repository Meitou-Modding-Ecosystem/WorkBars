using Meitou.Data.Ui;

namespace WorkBars.Tests;

/// <summary>
/// The room a long caption gets (docs/work-bars.md "Room for the caption"): a bar widened to its caption and kept centred, a short caption left at the
/// game's width, and the engine's private members the patch binds to still there with the shapes it reads, so an engine rename fails here rather
/// than quietly cutting captions off in the game.
/// </summary>
[Collection(OwnCaptionsCollection.Name)]
public sealed class TaskBarRoomTests
{
    /// <summary>
    /// The game's bar: about 11% of the window wide (the <c>Kenshi_ProgressBarPanel</c> layout), centred on x = 0.5.
    /// </summary>
    static readonly UiRect Game = new(0.5f - 0.112f / 2, 0.6f, 0.112f, 0.0306f);

    [Fact]
    public void A_caption_that_fits_keeps_the_games_bar() => Assert.Equal(Game, TaskBarRoom.Widened(Game, 120, 16, 1920));

    [Fact]
    public void A_long_caption_widens_the_bar_about_its_middle()
    {
        var wide = TaskBarRoom.Widened(Game, 400, 16, 1920);

        Assert.Equal((400 + 2 * TaskBarRoom.Margin * 16) / 1920, wide.Width, 0.0001f);
        Assert.Equal(Game.X + Game.Width / 2, wide.X + wide.Width / 2, 0.0001f);
        Assert.Equal(Game.Y, wide.Y);
        Assert.Equal(Game.Height, wide.Height);
    }

    [Fact]
    public void A_bar_is_never_wider_than_the_window() => Assert.Equal(1, TaskBarRoom.Widened(Game, 5000, 16, 1920).Width);

    [Theory]
    [InlineData(float.NaN, 16, 1920)]
    [InlineData(400, float.PositiveInfinity, 1920)]
    [InlineData(400, 16, 0)]
    public void A_measure_that_makes_no_sense_keeps_the_games_bar(float text, float height, float screen) =>
        Assert.Equal(Game, TaskBarRoom.Widened(Game, text, height, screen));

    [Fact]
    public void A_bigger_bar_grows_about_its_top_middle()
    {
        var big = TaskBarRoom.Scaled(Game, 3);

        Assert.Equal(Game.Width * 3, big.Width, 0.0001f);
        Assert.Equal(Game.Height * 3, big.Height, 0.0001f);
        Assert.Equal(Game.X + Game.Width / 2, big.X + big.Width / 2, 0.0001f);
        Assert.Equal(Game.Y, big.Y);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0.5f)]
    [InlineData(float.NaN)]
    public void A_bar_size_of_100_percent_or_less_keeps_the_games_bar(float scale) => Assert.Equal(Game, TaskBarRoom.Scaled(Game, scale));

    [Fact]
    public void A_bigger_bar_is_never_wider_than_the_window() => Assert.Equal(1, TaskBarRoom.Scaled(Game, 50).Width);

    [Fact]
    public void Big_text_makes_the_bar_taller_down_from_its_top()
    {
        var tall = TaskBarRoom.Taller(Game, 60, 1080);

        Assert.Equal(60 * TaskBarRoom.LineRoom / 1080, tall.Height, 0.0001f);
        Assert.Equal(Game with { Height = tall.Height }, tall);
    }

    [Fact]
    public void Text_that_fits_keeps_the_bars_height() => Assert.Equal(Game, TaskBarRoom.Taller(Game, 14, 1080));

    [Theory]
    [InlineData(14f, 100, 0)]
    [InlineData(14f, 50, 0)]
    [InlineData(14f, 200, 28)]
    [InlineData(14f, 250, 35)]
    [InlineData(20f, 500, TaskBarRoom.MaxTextPixels)]
    [InlineData(float.NaN, 200, 0)]
    public void Text_size_is_a_share_of_the_games_text_up_to_the_engines_largest(float standard, int percent, int pixels) =>
        Assert.Equal(pixels, TaskBarRoom.TextPixels(standard, percent));

    [Fact]
    public void Sized_text_sets_the_captions_pixels_and_leaves_the_rest_of_the_layout()
    {
        var text = Widget("Text", new Dictionary<string, string> { ["TextAlign"] = "Center" });
        var fill = Widget("ProgressBar", new Dictionary<string, string>());
        var layout = new MyGuiLayout("3.2.0", [Widget("Root", new Dictionary<string, string>(), fill, text)]);

        var sized = TaskBarRoom.WithTextPixels(layout, 40);

        Assert.Equal("40", sized.Find("Text")!.Properties["FontPixels"]);
        Assert.Equal("Center", sized.Find("Text")!.Properties["TextAlign"]);
        Assert.False(sized.Find("ProgressBar")!.Properties.ContainsKey("FontPixels"));
        Assert.False(layout.Find("Text")!.Properties.ContainsKey("FontPixels"));
    }

    [Fact]
    public void Own_captions_are_this_mods_bars_of_the_last_two_ticks()
    {
        OwnCaptions.Publish(["Dried meat", "Iron plates"]);
        OwnCaptions.Publish(["Dried meat (1 of 3)"]);

        Assert.True(OwnCaptions.Contains("Dried meat (1 of 3)"));
        Assert.True(OwnCaptions.Contains("Iron plates"));

        OwnCaptions.Publish([]);
        Assert.False(OwnCaptions.Contains("Iron plates"));
        Assert.False(OwnCaptions.Contains("Lockpicking (Chance 40%)"));

        OwnCaptions.Publish([]);
    }

    [Fact]
    public void Bar_and_text_size_start_at_the_games_and_go_up_to_five_times()
    {
        var settings = new WorkBarsSettings();

        Assert.Equal(100, settings.BarSize);
        Assert.Equal(100, settings.TextSize);
        Assert.Equal(100, WorkBarsSettings.MinSize);
        Assert.Equal(500, WorkBarsSettings.MaxSize);
    }

    /// <summary>
    /// A layout widget named <paramref name="name"/> with <paramref name="properties"/> and <paramref name="children"/>, at the whole parent.
    /// </summary>
    static MyGuiWidget Widget(string name, Dictionary<string, string> properties, params MyGuiWidget[] children) =>
        new("Widget", name, "", "", "Stretch", new UiRect(0, 0, 1, 1), true, properties, new Dictionary<string, string>(), children);

    [Fact]
    public void The_engines_bar_layout_and_text_measure_are_where_the_patch_looks()
    {
        var target = TaskBarRoom.Target();

        Assert.NotNull(target);
        Assert.True(TaskBarRoom.Bind(target!.DeclaringType!));
    }
}
