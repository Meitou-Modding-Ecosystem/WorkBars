namespace WorkBars.Tests;

/// <summary>
/// The tests that set or read <see cref="OwnCaptions"/>, which is one set for the whole game: run one at a time so they never see each other's bars.
/// </summary>
[CollectionDefinition(Name)]
public sealed class OwnCaptionsCollection
{
    /// <summary>
    /// The collection's name.
    /// </summary>
    public const string Name = "Own captions";
}
