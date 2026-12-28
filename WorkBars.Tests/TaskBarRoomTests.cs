using Meitou.Data.Ui;

namespace WorkBars.Tests;

/// <summary>
/// The room a long caption gets (docs/work-bars.md "Room for the caption"): a bar widened to its caption and kept centred, a short caption left at the
/// game's width, and the engine's private members the patch binds to still there with the shapes it reads, so an engine rename fails here rather
/// than quietly cutting captions off in the game.
/// </summary>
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
    public void The_engines_bar_layout_and_text_measure_are_where_the_patch_looks()
    {
        var target = TaskBarRoom.Target();

        Assert.NotNull(target);
        Assert.True(TaskBarRoom.Bind(target!.DeclaringType!));
    }
}
