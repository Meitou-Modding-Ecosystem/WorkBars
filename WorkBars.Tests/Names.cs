using Meitou.Data.Gameplay.Construction;

namespace WorkBars.Tests;

/// <summary>
/// Names that say where they came from: an item's is "item:" and its record, a craft's "craft:" and its name; the research is set by the test.
/// </summary>
sealed class Names : IWorkNames
{
    /// <summary>
    /// The research being worked (null: none).
    /// </summary>
    public (string Name, float Progress)? Researching { get; init; }

    /// <inheritdoc/>
    public string Item(string record) => "item:" + record;

    /// <inheritdoc/>
    public string Craft(CraftRecipe recipe) => "craft:" + recipe.Name;

    /// <inheritdoc/>
    public (string Name, float Progress)? Research(string bench) => Researching;
}
