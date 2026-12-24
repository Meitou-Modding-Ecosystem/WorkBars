# Work Bars

A floating progress bar over a character working a machine, the bar the game draws over someone picking a lock. The game draws none for
machine work (`Task_OperateMachine` is not a `ProgressBarTask`), so the mod sets the engine's code-mod bar, `CharacterCold.ModTaskBar`
(MeitouClient docs/modding.md "Task bars"). No engine change and no records: `WorkBars.mod` ships empty.

## Who gets a bar

- Each tick, after every other system (`SystemAnchor.End`), every character that did machine work that tick (`CharacterCold.Operating` at
  `OperateSite`) gets a bar: only the player's people unless **Bars for everyone** is on.
- A bar comes off at the first tick the character does no work at the machine, only while it is
  still this mod's: another mod's bar set since stays.
- The engine shows a mod bar over any character within the name tags' range and draws none over a carried character. Bars are display only:
  not saved, set again by the first tick after a load.

## What a bar shows

| Machine | Caption | Fill |
| --- | --- | --- |
| Crafting bench | the first queued craft (weapon model and item) | that craft's progress |
| Research bench | the research first in its owner's queue (a clan's bench: the clan's) | its share done, as the research window shows it |
| Farm | the crop | the plant being harvested |
| Any other machine with an output (stove, refinery, mine, well...) | the item it makes | progress to the next item |
| Training dummy | none: the game draws its own Training bar | |
| A machine with nothing of the above (a generator) | none | |

Names are the game's record names, translated through the mods' text sources as the game's windows show them.

## Captions from other mods

`WorkBarsApi` (type `WorkBars.WorkBarsApi`, assembly `WorkBars`) lets another mod add a short note to the bars this mod shows, without fighting
over the engine's one mod bar. Call it by reflection, so the other mod runs without Work Bars, and read `Version` first (1).

- `AddCaption(Func<World, CharacterId, string?>)`: asked once a tick for each character with a Work Bars bar, on the thread that ticks the
  world, after every other system. Its text, trimmed, goes after the caption in brackets ("Dried meat (taught by Hollin, x1.7)"); several mods'
  texts are joined by "; ". Null or blank adds nothing. The same function added twice counts once; one that throws is dropped.
- `RemoveCaption(...)`: takes it away from the next tick; false when it was not there.
- Only characters Work Bars shows a bar for get a caption; with Work Bars missing or its bars off, nothing is shown.

## Settings

Settings screen, Mods page, Work Bars:

- **Machine work bars** (on): off takes every bar of this mod away at the next tick.
- **Bars for everyone** (off, shown while the bars are on): also town workers and anyone else working a machine.

## Code

- `WorkBarsSystem`: who worked this tick and their bars. `WorkBarsApi`: other mods' captions. `MachineBars`: a machine's bar. `ProductionNames`: captions from the production system
  (each bench owner's research read once a tick). `ResearchViews`: a faction's research view (Meitou 0.27.1's per-faction research, found by
  reflection; an older game shows the single player's). `ShownBars`: setting and taking off this mod's bars.
- Tests (`WorkBars.Tests`) build machines and a world in memory: no game install.

## What's new

Once a world runs, when the mod is newer than the version the player last saw, the shared What's new window (GutenStructure
docs/whats-new.md) lists each release since from `WorkBars/changes.json` (newest first). Its X, Esc or a click outside it closes it and keeps
the version in the hidden setting `SeenVersion`. Each player-facing version bump adds an entry at the top.

## Languages

The mod's text is in every language Kenshi ships (GutenStructure docs/translations.md): `WorkBars/Locale/<code>.json` holds one catalogue per
language, embedded in the assembly. `ModText.Register` gives it to the engine for the settings and other engine-drawn texts; other texts go
through `ModText.Get`/`Format` where the mod makes them. A new or changed text needs its line in all nine catalogues (the shared tests check).

