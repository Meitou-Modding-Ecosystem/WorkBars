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
/// a caption that fits keeps the game's width. This mod's own bars (<see cref="OwnCaptions"/>) are also drawn at the settings' bar size and text size
/// (docs/work-bars.md "Bar and text size"). The engine's members are private, so they are found by name: on a game where one is missing or
/// changed nothing is patched and the bars keep the game's size.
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
    /// A caption's line height over its text height: a bar is made at least this much taller than its text.
    /// </summary>
    public const float LineRoom = 1.4f;

    /// <summary>
    /// The largest text the engine draws at an explicit pixel size (its <c>FontPixels</c> property).
    /// </summary>
    public const int MaxTextPixels = 96;

    /// <summary>
    /// The settings the sizes come from; null before <see cref="Patch"/>, then this mod's bars keep the game's size.
    /// </summary>
    static WorkBarsSettings? s_settings;

    /// <summary>
    /// The last layout made for a text size, with the game's layout and the pixels it was made from, so a frame of bars makes it once.
    /// </summary>
    static (MyGuiLayout From, int Pixels, MyGuiLayout Made)? s_sized;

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
    /// The player interface's window height in pixels.
    /// </summary>
    static FieldInfo? s_height;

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
    public static string Patch(Harmony harmony, WorkBarsSettings settings)
    {
        s_settings = settings;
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
        s_height = AccessTools.Field(player, "Height");
        s_standardPixels = AccessTools.Property(player, "StandardPixels");
        return s_measure is not null && s_width?.FieldType == typeof(int) && s_height?.FieldType == typeof(int)
            && s_standardPixels?.PropertyType == typeof(float);
    }

    // Harmony binds a prefix's parameters by these names: __instance for the view, __1 to __4 for the original's second to fifth.
#pragma warning disable IDE1006
    /// <summary>
    /// Sizes the bar about to be laid out at <c>__3</c> from the layout <c>__1</c>: any bar widened when its caption does not fit, this mod's also
    /// drawn at the settings' sizes and made tall enough for its text; leaves it be when anything cannot be measured.
    /// </summary>
    static void Prefix(object __instance, ref MyGuiLayout __1, ref MyGuiWidget __2, ref UiRect __3, TaskBar __4)
    {
        try
        {
            if (s_player?.GetValue(__instance) is not { } player) return;

            float standard = (float)s_standardPixels!.GetValue(player)!;
            float minimum = standard;
            bool own = s_settings is not null && OwnCaptions.Contains(__4.Text);
            if (own && s_settings is { } settings)
            {
                int pixels = TextPixels(standard, settings.TextSize);
                if (pixels > 0 && SizedRoot(__1, __2, pixels) is { } sized)
                {
                    (__1, __2) = sized;
                    minimum = pixels;
                }

                __3 = Scaled(__3, settings.BarSize / 100f);
            }

            if (Measured(player, __1, __4.Text, minimum) is not { } m) return;

            __3 = Widened(__3, m.Text, m.Height, m.Screen);
            if (own) __3 = Taller(__3, m.Height, m.ScreenHeight);
        }
        catch (Exception)
        {
            // A measure that fails leaves the bar as it was: never lose the bar over its room.
        }
    }
#pragma warning restore IDE1006

    /// <summary>
    /// <paramref name="text"/>'s width and height in pixels as the bar draws it, at least <paramref name="minimum"/> pixels high, and the window's
    /// width and height; null when the game cannot measure yet.
    /// </summary>
    static (float Text, float Height, float Screen, float ScreenHeight)? Measured(object player, MyGuiLayout layout, string text, float minimum)
    {
        if (text.Length == 0) return null;

        var size = s_measure!.Invoke(player, [Font(layout), text, 0f, minimum, null]);
        if (size is null) return null;

        var type = size.GetType();
        if (type.GetProperty("Width")?.GetValue(size) is not float width || type.GetProperty("Height")?.GetValue(size) is not float height) return null;

        return (width, height, (int)s_width!.GetValue(player)!, (int)s_height!.GetValue(player)!);
    }

    /// <summary>
    /// The layout made for <paramref name="pixels"/> and its root in the place of <paramref name="root"/>, which the engine positions the bar by
    /// (a copied widget is another key); null when <paramref name="root"/> is not one of the layout's roots.
    /// </summary>
    static (MyGuiLayout Layout, MyGuiWidget Root)? SizedRoot(MyGuiLayout layout, MyGuiWidget root, int pixels)
    {
        int index = -1;
        for (int i = 0; i < layout.Roots.Count && index < 0; i++)
        {
            if (ReferenceEquals(layout.Roots[i], root)) index = i;
        }

        if (index < 0) return null;

        var sized = SizedLayout(layout, pixels);
        return (sized, sized.Roots[index]);
    }

    /// <summary>
    /// The layout made for <paramref name="pixels"/>, kept from the last call when it was made from the same game layout.
    /// </summary>
    static MyGuiLayout SizedLayout(MyGuiLayout layout, int pixels)
    {
        if (s_sized is { } last && ReferenceEquals(last.From, layout) && last.Pixels == pixels) return last.Made;

        var made = WithTextPixels(layout, pixels);
        s_sized = (layout, pixels, made);
        return made;
    }

    /// <summary>
    /// The caption's pixel height for a text size of <paramref name="percent"/> of the game's <paramref name="standard"/> text, at most
    /// <see cref="MaxTextPixels"/>; 0 at 100% or less, when the game's own text size is kept.
    /// </summary>
    public static int TextPixels(float standard, int percent)
    {
        if (percent <= 100 || !float.IsFinite(standard) || standard <= 0) return 0;

        return Math.Min(MaxTextPixels, (int)MathF.Round(standard * percent / 100f));
    }

    /// <summary>
    /// <paramref name="layout"/> with its caption, the <c>Text</c> widget, drawn <paramref name="pixels"/> high (the engine's <c>FontPixels</c>).
    /// </summary>
    public static MyGuiLayout WithTextPixels(MyGuiLayout layout, int pixels) =>
        layout with { Roots = layout.Roots.Select(root => WithTextPixels(root, pixels, inText: false)).ToList() };

    /// <summary>
    /// <paramref name="widget"/> and its children, the <c>Text</c> widget and any part under it drawn <paramref name="pixels"/> high.
    /// </summary>
    static MyGuiWidget WithTextPixels(MyGuiWidget widget, int pixels, bool inText)
    {
        bool text = inText || widget.Name == "Text";
        var children = widget.Children.Select(child => WithTextPixels(child, pixels, text)).ToList();
        if (!text) return widget with { Children = children };

        var properties = new Dictionary<string, string>(widget.Properties.Count + 1);
        foreach (var (key, value) in widget.Properties) properties[key] = value;
        properties["FontPixels"] = pixels.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return widget with { Properties = properties, Children = children };
    }

    /// <summary>
    /// The bar at <paramref name="at"/> drawn <paramref name="scale"/> times as wide and as tall, its top edge kept and its middle kept over the
    /// character; as it was at a scale of 1 or less, or one that is not a number. Never wider than the window.
    /// </summary>
    public static UiRect Scaled(UiRect at, float scale)
    {
        if (!float.IsFinite(scale) || scale <= 1) return at;

        float width = Math.Min(1, at.Width * scale);
        return at with { X = at.X + (at.Width - width) / 2, Width = width, Height = at.Height * scale };
    }

    /// <summary>
    /// The bar at <paramref name="at"/> made tall enough for a caption <paramref name="textHeight"/> pixels high (<see cref="LineRoom"/>) in a
    /// window <paramref name="screenPixels"/> high, growing down from its top edge; as it was when the caption fits.
    /// </summary>
    public static UiRect Taller(UiRect at, float textHeight, float screenPixels)
    {
        if (screenPixels <= 0 || !float.IsFinite(textHeight)) return at;

        float needed = Math.Min(1, textHeight * LineRoom / screenPixels);
        return needed <= at.Height ? at : at with { Height = needed };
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
