using System.Reflection;
using HarmonyLib;
using Meitou.Data.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace WorkBars;

/// <summary>
/// Room for a long caption (docs/work-bars.md "Room for the caption"): the engine draws a floating bar at the fixed width of the game's
/// <c>Kenshi_ProgressBarPanel</c> layout, so a caption with a count and a time left would be cut off. A Harmony prefix on the engine's
/// <c>StealthView.AddTaskBar</c> widens a bar whose caption does not fit to the caption's measured width and keeps it centred on the character;
/// a caption that fits keeps the game's width. The engine's members are private, so they are found by name: on a game where one is missing or
/// changed nothing is patched and the bars keep the game's width.
/// </summary>
public static class TaskBarRoom
{
    /// <summary>
    /// The engine's floating bar view, by full name, in the game's assembly (the one with <see cref="ModContext"/>).
    /// </summary>
    public const string ViewType = "Meitou.Game.Ui.StealthView";

    /// <summary>
    /// The view's method that lays out one bar: <c>void AddTaskBar(List&lt;UiControl&gt;, MyGuiLayout, MyGuiWidget, UiRect at, TaskBar, string)</c>.
    /// </summary>
    public const string TargetMethod = "AddTaskBar";

    /// <summary>
    /// The player interface's text measure: <c>UiPainter.TextSize? MeasureUiText(string font, string text, float wrap, float minimumPixels, float? scale)</c>.
    /// </summary>
    public const string MeasureMethod = "MeasureUiText";

    /// <summary>
    /// The font a caption is drawn in when the layout names none.
    /// </summary>
    const string DefaultFont = "Kenshi_StandardFont_Medium";

    /// <summary>
    /// The room left on each side of a widened caption, in the caption's text height: the bar's frame and a little air.
    /// </summary>
    public const float Margin = 0.6f;

    /// <summary>
    /// The view's player interface, found on the view by its type.
    /// </summary>
    static FieldInfo? s_player;

    /// <summary>
    /// The player interface's text measure.
    /// </summary>
    static MethodInfo? s_measure;

    /// <summary>
    /// The player interface's window width in pixels.
    /// </summary>
    static FieldInfo? s_width;

    /// <summary>
    /// The player interface's standard text pixels, the least a caption is drawn at.
    /// </summary>
    static PropertyInfo? s_standardPixels;

    /// <summary>
    /// Whether the prefix is on, so a second call patches nothing.
    /// </summary>
    static bool s_patched;

    /// <summary>
    /// Patches the engine's bar layout; the line for the log. Never throws: a game without the members only says so.
    /// </summary>
    public static string Patch(Harmony harmony)
    {
        if (s_patched) return "Work Bars: long captions widen their bars";
        if (Target() is not { } target || !Bind(target.DeclaringType!)) return "Work Bars: this game's bars could not be widened: long captions are cut off";

        try
        {
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(TaskBarRoom), nameof(Prefix)));
        }
        catch (Exception e)
        {
            return $"Work Bars: the bars could not be widened ({e.Message}): long captions are cut off";
        }

        s_patched = true;
        return "Work Bars: long captions widen their bars";
    }

    /// <summary>
    /// The engine's <c>StealthView.AddTaskBar</c> with the parameters the prefix reads; null on a game where it is missing or changed.
    /// </summary>
    public static MethodInfo? Target()
    {
        var view = typeof(ModContext).Assembly.GetType(ViewType);
        if (view is null) return null;

        var method = AccessTools.Method(view, TargetMethod);
        if (method?.GetParameters() is not [_, { ParameterType: var layout }, _, { ParameterType: var at }, { ParameterType: var bar }, ..]) return null;

        return layout == typeof(MyGuiLayout) && at == typeof(UiRect) && bar == typeof(TaskBar) ? method : null;
    }

    /// <summary>
    /// Finds the player interface's members the prefix measures with; false when one is missing or changed.
    /// </summary>
    public static bool Bind(Type view)
    {
        s_player = AccessTools.GetDeclaredFields(view).FirstOrDefault(f => f.FieldType.Name == "PlayerInterface");
        if (s_player is null) return false;

        var player = s_player.FieldType;
        s_measure = AccessTools.Method(player, MeasureMethod, [typeof(string), typeof(string), typeof(float), typeof(float), typeof(float?)]);
        s_width = AccessTools.Field(player, "Width");
        s_standardPixels = AccessTools.Property(player, "StandardPixels");
        return s_measure is not null && s_width?.FieldType == typeof(int) && s_standardPixels?.PropertyType == typeof(float);
    }

    // Harmony binds a prefix's parameters by these names: __instance for the view, __1 and __3 for the original's second and fourth.
#pragma warning disable IDE1006
    /// <summary>
    /// Widens the bar about to be laid out at <c>__3</c> when its caption does not fit; leaves it be when anything cannot be measured.
    /// </summary>
    static void Prefix(object __instance, MyGuiLayout __1, ref UiRect __3, TaskBar __4)
    {
        try
        {
            if (Measured(__instance, __1, __4.Text) is { } m) __3 = Widened(__3, m.Text, m.Height, m.Screen);
        }
        catch (Exception)
        {
            // A measure that fails leaves the game's width: never lose the bar over its room.
        }
    }
#pragma warning restore IDE1006

    /// <summary>
    /// <paramref name="text"/>'s width and height in pixels as the bar draws it, and the window's width; null when the game cannot measure yet.
    /// </summary>
    static (float Text, float Height, float Screen)? Measured(object view, MyGuiLayout layout, string text)
    {
        if (text.Length == 0 || s_player?.GetValue(view) is not { } player) return null;

        float minimum = (float)s_standardPixels!.GetValue(player)!;
        var size = s_measure!.Invoke(player, [Font(layout), text, 0f, minimum, null]);
        if (size is null) return null;

        var type = size.GetType();
        if (type.GetProperty("Width")?.GetValue(size) is not float width || type.GetProperty("Height")?.GetValue(size) is not float height) return null;

        return (width, height, (int)s_width!.GetValue(player)!);
    }

    /// <summary>
    /// The font of the layout's caption, its <c>Text</c> widget's.
    /// </summary>
    static string Font(MyGuiLayout layout)
    {
        foreach (var root in layout.Roots)
        {
            foreach (var widget in root.DescendantsAndSelf())
            {
                if (widget.Name == "Text" && widget.Properties.TryGetValue("FontName", out var font)) return font;
            }
        }

        return DefaultFont;
    }

    /// <summary>
    /// The bar at <paramref name="at"/> (fractions of the window) made wide enough for a caption <paramref name="textPixels"/> wide and
    /// <paramref name="textHeight"/> high, with <see cref="Margin"/> on each side, in a window <paramref name="screenPixels"/> wide, and moved left
    /// by half of what it grew so it stays centred; as it was when the caption fits. Never wider than the window.
    /// </summary>
    public static UiRect Widened(UiRect at, float textPixels, float textHeight, float screenPixels)
    {
        if (screenPixels <= 0 || !float.IsFinite(textPixels) || !float.IsFinite(textHeight)) return at;

        float needed = Math.Min(1, (textPixels + 2 * Margin * Math.Max(0, textHeight)) / screenPixels);
        if (needed <= at.Width) return at;

        return at with { X = at.X - (needed - at.Width) / 2, Width = needed };
    }
}
