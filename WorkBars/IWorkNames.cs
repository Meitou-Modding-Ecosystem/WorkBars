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
    /// The research being worked, first in the queue, and its share done (0..1); null with an empty queue.
    /// </summary>
    (string Name, float Progress)? Research();
}
