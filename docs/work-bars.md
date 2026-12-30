# Work Bars

A floating progress bar over a character working a machine, the bar the game draws over someone picking a lock. The game draws none for
machine work (`Task_OperateMachine` is not a `ProgressBarTask`), so the mod sets the engine's code-mod bar, `CharacterCold.ModTaskBar`
(MeitouClient docs/modding.md "Task bars"). No engine change and no records: `WorkBars.mod` ships empty; one Harmony patch widens the
engine's bar for long captions.

## Who gets a bar

- Each tick, after every other system (`SystemAnchor.End`), every character that did machine work that tick (`CharacterCold.Operating` at
  `OperateSite`) gets a bar: only the player's people unless **Bars for everyone** is on.
- A bar comes off at the first tick the character does no work at the machine, only while it is
  still this mod's: another mod's bar set since stays.
- The engine shows a mod bar over any character within the name tags' range and draws none over a carried character. Bars are not saved, set
  again by the first tick after a load; only the bills' amounts go into the save ("Queue count").

## What a bar shows

| Machine | Caption | Fill |
| --- | --- | --- |
| Crafting bench | the craft it works on (weapon model and item): the first queued, or with crafting bills the first bill that needs work | that craft's progress |
| Research bench | the research first in its owner's queue (a clan's bench: the clan's) | its share done, as the research window shows it |
| Farm | the crop | the plant being harvested |
| Any other machine with an output (stove, refinery, mine, well...) | the item it makes | progress to the next item |
| Training dummy | none: the game draws its own Training bar | |
| A machine with nothing of the above (a generator) | none | |

Names are the game's record names, translated through the mods' text sources as the game's windows show them. After the name, in brackets,
come the queue count and the time left (each when its setting is on and it has one), then other mods' captions: "Plank (3 of 10, ~2h 10m;
taught by Hollin)".

### Queue count

Crafting bills (Meitou 0.53.0, read by reflection so older games run the mod without it):

- A bill that makes a fixed amount shows which one of how many is being made: "3 of 10". The game keeps only what is left, so the mod notes
  the amount the first time it sees the bill (a bill first seen part made counts from what was left then) and adds what the player adds later.
  The amounts go into the save (`IModSaveData`); a bill is forgotten once its bench is worked without it.
- A bill that crafts until the settlement holds a stock shows that stock against its target: "4 of 10 in stock" (with the bill's grade filter
  on a game that has one).
- A craft without a bill (an older game) shows no count.

### Time left

About how much game time is left until the bar fills: "~25m", "~2h 10m" (to 5 minutes), "~3d 4h". Measured from how fast the bar fills over
game hours (at least 0.05 h a measurement, smoothed), so the worker's skill, power and the game speed all count. It shows once a bar has filled
for a while, starts again when the caption changes and is not saved.

### Room for the caption

The engine draws the bar at a fixed width (the game's `Kenshi_ProgressBarPanel` layout). A Harmony prefix on the engine's private
`StealthView.AddTaskBar` (`TaskBarRoom`) widens a bar whose caption does not fit to the caption's measured width (`PlayerInterface.MeasureUiText`,
plus a margin) and keeps it centred; a caption that fits keeps the game's width, so the game's own bars look as before. On a game where those
members are missing or changed nothing is patched (the log says so) and long captions are cut off; `TaskBarRoomTests` fails on such an engine.

### Bar and text size

The same prefix sizes this mod's own bars, told from the game's and other mods' by caption (`OwnCaptions`: the captions set at the last two ticks,
as the frame on screen can be a tick behind). No engine change:

- **Bar size**: the bar is drawn that share of the game's width and height, its top edge kept at the character's feet and its middle over them
  (`TaskBarRoom.Scaled`), never wider than the window.
- **Bar text size**: the layout's `Text` widget gets the engine's `FontPixels` property, that share of the game's standard text pixels
  (`PlayerInterface.StandardPixels`), at most 96 (the engine's largest). The copied layout's root goes in the root parameter too, as the engine
  positions the bar by that widget. The bar then widens for the caption and grows down until it is 1.4 times the text's height.

The game's lockpicking and training bars and other mods' bars keep the game's size.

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
- **Show queue count** (on, shown while the bars are on): a crafting bill's count ("Queue count").
- **Show time left** (on, shown while the bars are on): the time left ("Time left").
- **Bar size (%)** (100, 100 to 500 in steps of 25, shown while the bars are on): how large this mod's bars are drawn ("Bar and text size").
- **Bar text size (%)** (100, 100 to 500 in steps of 25, shown while the bars are on): how large their caption is drawn ("Bar and text size").

## Code

- `WorkBarsSystem`: who worked this tick and their bars. `WorkBarsApi`: other mods' captions. `MachineBars`: a machine's bar. `ProductionNames`: captions from the production system
  (each bench owner's research read once a tick). `ResearchViews`: a faction's research view (Meitou 0.27.1's per-faction research, found by
  reflection; an older game shows the single player's). `ShownBars`: setting and taking off this mod's bars. `CraftBills`: a bench's bills, by reflection. `BillTotals`: the bills' amounts, saved.
  `WorkRates`: how fast each bar fills. `BarDetails`: the count, the time left and the caption's brackets.
  `TaskBarRoom`: the patch that widens a bar for its caption and sizes this mod's. `OwnCaptions`: which bars are this mod's.
- Tests (`WorkBars.Tests`) build machines and a world in memory: no game install.

## What's new

Once a world runs, when the mod is newer than the version the player last saw, the shared What's new window (GutenStructure
docs/whats-new.md) lists each release since from `WorkBars/changes.json` (newest first). Its X, Esc or a click outside it closes it and keeps
the version in the hidden setting `SeenVersion`. Each player-facing version bump adds an entry at the top.

## Languages

The mod's text is in every language Kenshi ships (GutenStructure docs/translations.md): `WorkBars/Locale/<code>.json` holds one catalogue per
language, embedded in the assembly. `ModText.Register` gives it to the engine for the settings and other engine-drawn texts; other texts go
through `ModText.Get`/`Format` where the mod makes them. A new or changed text needs its line in all nine catalogues (the shared tests check).

