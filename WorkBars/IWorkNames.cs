using Meitou.Data.Gameplay.Construction;

namespace WorkBars;

/// <summary>
/// The names a bar's caption shows, as the game's windows show them (translated through the mods' text sources).
/// </summary>
public interface IWorkNames
{
    /// <summary>
    /// The name of item record <paramref name="record"/> (the record id when it is not an item).
    /// </summary>
    string Item(string record);

    /// <summary>
    /// The name of the craft <paramref name="recipe"/> makes.
    /// </summary>
    string Craft(CraftRecipe recipe);

    /// <summary>
    /// The research the bench at site <paramref name="bench"/> works on, first in its owner's queue, and its share done (0..1); null with an empty
    /// queue or an owner with no research.
    /// </summary>
    (string Name, float Progress)? Research(string bench);
}
